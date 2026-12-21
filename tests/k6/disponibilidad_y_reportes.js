import http from 'k6/http';
import { check, sleep } from 'k6';

// IMPORTANTE: Ejecutar EXCLUSIVAMENTE contra servidor local + PostgreSQL 19 local (clinica_dental).
// Valida latencia p95 < 300 ms y 0 errores HTTP 500 en disponibilidad pública y reportes administrativos.

const BASE_URL = __ENV.BASE_URL || 'http://127.0.0.1:5188';
const SEED_PASSWORD = __ENV.SEED_PASSWORD || 'Clinica2026!';
const PROFESIONAL_ID = '30000000-0000-4000-8000-000000000001';
const SERVICIO_ID = '40000000-0000-4000-8000-000000000001';

export const options = {
  vus: 15,
  duration: '15s',
  thresholds: {
    http_req_duration: ['p(95)<300'],
    http_req_failed: ['rate==0'],
  },
};

function extractAntiforgeryToken(html) {
  const match = html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/i);
  if (!match) {
    throw new Error('No se encontró __RequestVerificationToken.');
  }
  return match[1];
}

function buildCookieHeader() {
  const jar = http.cookieJar();
  const cookies = jar.cookiesForURL(BASE_URL);
  const parts = [];
  for (const name of Object.keys(cookies)) {
    if (cookies[name] && cookies[name].length > 0) {
      parts.push(`${name}=${cookies[name][0]}`);
    }
  }
  return parts.join('; ');
}

function nextWeekdayIso() {
  const d = new Date();
  d.setDate(d.getDate() + 3);
  if (d.getDay() === 0) {
    d.setDate(d.getDate() + 1);
  }
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

export function setup() {
  // 1. Login como Dr. Oscar Cavero (inicia en ODONTOLOGO)
  const loginPage = http.get(`${BASE_URL}/auth/login`);
  const loginToken = extractAntiforgeryToken(loginPage.body);

  const loginRes = http.post(
    `${BASE_URL}/auth/login`,
    {
      __RequestVerificationToken: loginToken,
      email: 'oscar.cavero@clinicadental.bo',
      password: SEED_PASSWORD,
    },
    { redirects: 0 }
  );

  if (loginRes.status !== 302) {
    throw new Error(`Login Dr. Oscar Cavero falló con estado ${loginRes.status}`);
  }

  // 2. Obtener Antiforgery en /clinico/agenda y cambiar active_role a ADMINISTRADOR
  const agendaRes = http.get(`${BASE_URL}/clinico/agenda`);
  const switchToken = extractAntiforgeryToken(agendaRes.body);

  const switchRes = http.post(
    `${BASE_URL}/auth/switch-role`,
    {
      __RequestVerificationToken: switchToken,
      targetRole: 'ADMINISTRADOR',
    },
    { redirects: 0 }
  );

  if (switchRes.status !== 302) {
    throw new Error(`Cambio a ADMINISTRADOR falló con estado ${switchRes.status}`);
  }

  return {
    adminCookie: buildCookieHeader(),
    fecha: nextWeekdayIso(),
  };
}

export default function (data) {
  const headers = { Cookie: data.adminCookie };

  const healthRes = http.get(`${BASE_URL}/health`);
  check(healthRes, { 'health 200': (r) => r.status === 200 });

  const horariosRes = http.get(
    `${BASE_URL}/api/horarios?profesionalId=${PROFESIONAL_ID}&servicioId=${SERVICIO_ID}&fecha=${data.fecha}`
  );
  check(horariosRes, { 'horarios 200': (r) => r.status === 200 });

  const dashRes = http.get(`${BASE_URL}/api/reportes/dashboard`, { headers });
  check(dashRes, { 'dashboard 200': (r) => r.status === 200 });

  const ingresosRes = http.get(`${BASE_URL}/api/reportes/ingresos`, { headers });
  check(ingresosRes, { 'ingresos 200': (r) => r.status === 200 });

  sleep(0.1);
}
