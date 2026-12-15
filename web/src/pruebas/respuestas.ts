import { vi } from "vitest";
import type { Saldo } from "../api";

export const SALDO_AS10233: Saldo = {
  asesora: "AS-10233",
  disponible: 2100,
  en_transito: [{ lote: "L-4", puntos: 700, disponible_desde: "2026-11-20T15:00:00-05:00" }],
  por_vencer: [
    { lote: "L-3", puntos: 1300, vence: "2026-11-29T23:59:59-05:00" },
    { lote: "L-2", puntos: 800, vence: "2026-12-20T23:59:59-05:00" },
  ],
  redenciones_recientes: [],
  calculado_en: "2026-11-19T08:12:00-05:00",
};

export const json = (status: number, cuerpo: unknown) =>
  new Response(JSON.stringify(cuerpo), { status, headers: { "Content-Type": "application/json" } });

/** Reemplaza fetch con una función que responde según la ruta. */
export function simularFetch(manejar: (url: string, init?: RequestInit) => Response | Promise<Response>) {
  const espia = vi.fn(async (url: string, init?: RequestInit) => manejar(url, init));
  vi.stubGlobal("fetch", espia);
  return espia;
}
