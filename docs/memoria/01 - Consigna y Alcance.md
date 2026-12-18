---
title: Consigna y Alcance Oficial
tags:
  - consigna
  - requerimientos
  - rubrica
aliases:
  - Documento Oficial
  - Alcance
---

# 📋 Consigna y Alcance Oficial

> [!info] Fuente
> Basado en `Proyecto_Final_Programacion_IV_Clinica_Dental.docx`. Hub principal: [[00 - Inicio - Clinica Dental]].

## 1. Escenario de Negocio
Clínica dental con **1 secretaria** y **3 odontólogos** (uno especializado en **odontopediatría**) que necesita digitalizar sus procesos administrativos y clínicos, además de ofrecer un portal web para consultar servicios/profesionales y reservar citas por Internet. Debe ser extensible para agregar nuevos profesionales y servicios.

### Profesionales Base (Datos Ficticios de Referencia)
| Profesional | Especialidad | Rol adicional |
|---|---|---|
| Dr. Oscar Cavero | Odontología general | Puede asumir también `ADMINISTRADOR` |
| Dra. Noemí Flores | Odontología general | — |
| Dra. Gabriela Rojas | Odontopediatría | Atiende área infantil |

## 2. Catálogo Base de Servicios (Sección 4.1)
Configurables en duración y precio, asignados solo a profesionales habilitados (`RN-04`, `RN-05`):

| Código | Servicio | Área | Duración |
|---|---|---|---|
| `SER-01` | Consulta odontológica | General | 30 min |
| `SER-02` | Limpieza dental | General | 45 min |
| `SER-03` | Restauración dental | General | 45 min |
| `SER-04` | Extracción dental simple | General | 45 min |
| `SER-05` | Evaluación de salud bucal | General | 30 min |
| `SER-06` | Blanqueamiento dental | General | 60 min |
| `SER-07` | Consulta odontopediátrica | Infantil | 30 min |
| `SER-08` | Aplicación de flúor infantil | Infantil | 20 min |
| `SER-09` | Sellado de fosas y fisuras | Infantil | 30 min |
| `SER-10` | Restauración dental infantil | Infantil | 45 min |

## 3. Flujo Obligatorio de Defensa (Sección 22)
Durante la defensa se debe demostrar el flujo integrado punta a punta:

```mermaid
flowchart LR
    A["1. Paciente reserva cita web"] --> B["2. Secretaria visualiza y confirma"]
    B --> C["3. Paciente llega a recepción"]
    C --> D["4. Odontólogo registra diagnóstico y tratamiento"]
    D --> E["5. Secretaria registra pago parcial/total"]
    E --> F["6. Administrador consulta reportes actualizados"]
```

## 4. Entregables y Rúbrica (100 Puntos)
- **Fecha límite:** **22 de diciembre de 2026** (individual o grupal).
- **Entregables (Sección 18):** Código fuente (Visual Studio), script SQL + datos ficticios, Diagrama MER actualizado, diseño arquitectónico, mockups de **interfaces principales**, informe final técnico, manual de usuario por roles, evidencias de pruebas y defensa funcional.
- **Rúbrica (Sección 19):**
  - Implementación web y PostgreSQL: **50 pts**
  - Interfaces, reglas, seguridad y validaciones: **30 pts**
  - Documentación y defensa: **20 pts**

Ver desglose detallado de alcance en [[06 - Modulos Obligatorios y Opcionales]] y pruebas en [[07 - Pruebas y Verificacion]].
