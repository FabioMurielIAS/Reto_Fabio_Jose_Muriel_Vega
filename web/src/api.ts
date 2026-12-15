import type { ErrorCampo } from "./validacion";

export interface Consumo { lote: string; puntos: number; vence: string }
export interface Redencion {
  id: string; asesora: string; centro: string | null; premio: string; cantidad: number; puntos: number;
  consumos: Consumo[]; saldo_disponible: number; fecha_hora: string;
}
export interface Saldo {
  asesora: string;
  disponible: number;
  en_transito: { lote: string; puntos: number; disponible_desde: string }[];
  por_vencer: { lote: string; puntos: number; vence: string }[];
  redenciones_recientes: Redencion[];
  calculado_en: string;
}

export type ResultadoSaldo =
  | { tipo: "ok"; saldo: Saldo }
  | { tipo: "no-encontrada" }
  | { tipo: "sesion-vencida" }
  | { tipo: "error" }; // red, 5xx o tiempo agotado: NUNCA se traduce a "0 puntos" (incidente del 16-nov)

export type ResultadoRedencion =
  | { tipo: "creada"; redencion: Redencion }
  | { tipo: "invalida"; errores: ErrorCampo[] }
  | { tipo: "conflicto"; codigo: string; mensaje: string }
  | { tipo: "sesion-vencida" }
  | { tipo: "incierto" }; // no sabemos si quedó registrada: se reintenta con la MISMA clave

const LIMITE_MS = 10_000;

async function pedir(url: string, init: RequestInit): Promise<Response | null> {
  try {
    return await fetch(url, { ...init, cache: "no-store", signal: AbortSignal.timeout(LIMITE_MS) });
  } catch {
    return null;
  }
}

export async function crearSesion(usuario: string, rol: string, centro: string): Promise<string | null> {
  const r = await pedir("/dev/sesion", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ usuario, rol, centro }),
  });
  return r?.ok ? ((await r.json()) as { token: string }).token : null;
}

export async function consultarSaldo(token: string, codigo: string): Promise<ResultadoSaldo> {
  const r = await pedir(`/api/v1/asesoras/${encodeURIComponent(codigo)}/puntos`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  if (r === null || r.status >= 500) return { tipo: "error" };
  if (r.status === 401) return { tipo: "sesion-vencida" };
  if (r.status === 404) return { tipo: "no-encontrada" };
  if (!r.ok) return { tipo: "error" };
  return { tipo: "ok", saldo: (await r.json()) as Saldo };
}

export async function redimir(token: string, premio: string, cantidad: number, clave: string): Promise<ResultadoRedencion> {
  const r = await pedir("/api/v1/redenciones", {
    method: "POST",
    headers: { Authorization: `Bearer ${token}`, "Content-Type": "application/json", "Idempotency-Key": clave },
    body: JSON.stringify({ premio, cantidad }),
  });
  if (r === null || r.status >= 500) return { tipo: "incierto" };
  if (r.status === 201) return { tipo: "creada", redencion: (await r.json()) as Redencion };
  if (r.status === 400) return { tipo: "invalida", errores: ((await r.json()) as { errores: ErrorCampo[] }).errores };
  if (r.status === 409) {
    const c = (await r.json()) as { codigo: string; mensaje: string };
    return { tipo: "conflicto", codigo: c.codigo, mensaje: c.mensaje };
  }
  if (r.status === 401) return { tipo: "sesion-vencida" };
  return { tipo: "conflicto", codigo: "NO_PERMITIDO", mensaje: "Tu sesión no puede redimir premios." };
}
