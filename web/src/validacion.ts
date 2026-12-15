import { CATALOGO } from "./catalogo";

// Mismas reglas que el servidor (ValidacionSolicitud.cs): premio del catálogo y cantidad entera de 1 a 3.
export const CANTIDAD_MINIMA = 1;
export const CANTIDAD_MAXIMA = 3;

export interface ErrorCampo {
  campo: string;
  mensaje: string;
}

export function validarRedencion(premio: string, cantidadTexto: string): ErrorCampo[] {
  const errores: ErrorCampo[] = [];
  if (!CATALOGO.some((p) => p.codigo === premio)) {
    errores.push({ campo: "premio", mensaje: "Elige un premio del catálogo." });
  }
  const cantidad = Number(cantidadTexto);
  if (!/^\d+$/.test(cantidadTexto) || !Number.isInteger(cantidad) || cantidad < CANTIDAD_MINIMA || cantidad > CANTIDAD_MAXIMA) {
    errores.push({ campo: "cantidad", mensaje: `La cantidad debe ser un número entero de ${CANTIDAD_MINIMA} a ${CANTIDAD_MAXIMA}.` });
  }
  return errores;
}

const CODIGO_ASESORA = /^AS-\d{5}$/;

export function validarCodigoAsesora(codigo: string): string | null {
  return CODIGO_ASESORA.test(codigo.trim().toUpperCase()) ? null : "Escribe el código como AS- y 5 números, por ejemplo AS-10233.";
}
