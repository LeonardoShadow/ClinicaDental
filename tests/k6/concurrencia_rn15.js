import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

// IMPORTANTE: Ejecutar EXCLUSIVAMENTE contra servidor local + PostgreSQL 19 local (clinica_dental).
// Nunca ejecutar pruebas de ráfaga concurrente contra Supabase Free Tier.

const BASE_URL = __ENV.BASE_URL || 'http://127.0.0.1:5188';
const SEED_PASSWORD = __ENV.SEED_PASSWORD || 'Clinica2026!';
const PROFESIONAL_ID = '30000000-0000-4000-8000-000000000001'; // Dr. Oscar Cavero
const SERVICIO_ID = '40000000-0000-4000-8000-000000000001'; // SER-01 Consulta odontológica

const reservasExitosas = new Counter('reservas_exitosas');
const conflictosRn15 = new Counter('conflictos_rn15');
const erroresServidor = new Counter('errores_servidor');

export const options = {
  scenarios: {
    concurrencia_50_vus_rn15: {
      executor: 'per-vu-iterations',
      vus: 50,
      iterations: 1,
      maxDuration: '60s',
    },
  },
  thresholds: {
    reservas_exitosas: ['count==1'],
    conflictos_rn15: ['count==49'],
    errores_servidor: ['count==0'],
  },
};

function extractAntiforgeryToken(html) {
  const match = html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/i);
  if (!match) {
    throw new Error('No se encontró __RequestVerificationToken en /auth/login');
  }
  return match[1];
}

function buildAuthCookieHeader(res) {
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

function formatDateIso(date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

export function setup() {
  // 1. Login SSR como María López (PACIENTE)
  const loginPage = http.get(`${BASE_URL}/auth/login`);
  if (loginPage.status !== 200) {
    throw new Error(`GET /auth/login falló con estado ${loginPage.status}`);
  }
  const token = extractAntiforgeryToken(loginPage.body);

  const loginRes = http.post(
    `${BASE_URL}/auth/login`,
    {
      __RequestVerificationToken: token,
      email: 'maria.lopez@ejemplo.bo',
      password: SEED_PASSWORD,
    },
    { redirects: 0 }
  );

  if (loginRes.status !== 302) {
    throw new Error(`POST /auth/login falló con estado ${loginRes.status}`);
  }

  const cookieHeader = buildAuthCookieHeader(loginRes);
  if (!cookieHeader.includes('.ClinicaDental.Auth=')) {
    throw new Error('No se recibió cookie .ClinicaDental.Auth tras el login.');
  }

  // 2. Buscar el primer slot disponible en los próximos 30 días
  const now = new Date();
  let chosenSlot = null;

  for (let offset = 2; offset <= 30; offset++) {
    const candidate = new Date(now.getFullYear(), now.getMonth(), now.getDate() + offset);
    if (candidate.getDay() === 0) {
      continue;
    }

    const iso = formatDateIso(candidate);
    const res = http.get(
      `${BASE_URL}/api/horarios?profesionalId=${PROFESIONAL_ID}&servicioId=${SERVICIO_ID}&fecha=${iso}`
    );

    if (res.status === 200) {
      const slots = res.json();
      if (Array.isArray(slots) && slots.length > 0 && slots[0].fechaHoraInicio) {
        chosenSlot = slots[0].fechaHoraInicio;
        break;
      }
    }
  }

  if (!chosenSlot) {
    throw new Error('No se encontró ningún horario disponible para ejecutar la prueba k6 RN-15.');
  }

  return {
    cookieHeader,
    profesionalId: PROFESIONAL_ID,
    servicioId: SERVICIO_ID,
    fechaHoraInicio: chosenSlot,
  };
}

export default function (data) {
  const payload = JSON.stringify({
    profesionalId: data.profesionalId,
    servicioId: data.servicioId,
    fechaHoraInicio: data.fechaHoraInicio,
    motivoConsulta: `Ráfaga k6 RN-15 VU-${__VU}`,
  });

  const res = http.post(`${BASE_URL}/api/citas/reservar`, payload, {
    headers: {
      'Content-Type': 'application/json',
      Cookie: data.cookieHeader,
    },
  });

  if (res.status === 201) {
    reservasExitosas.add(1);
  } else if (res.status === 409) {
    conflictosRn15.add(1);
  } else if (res.status >= 500) {
    erroresServidor.add(1);
  }

  check(res, {
    'respuesta válida (201 éxito o 409 conflicto GiST RN-15)': (r) => r.status === 201 || r.status === 409,
    'cero errores 500': (r) => r.status < 500,
  });
}
