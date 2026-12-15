// El contrato solo tiene dos endpoints (no hay endpoint de catálogo): el catálogo vigente del centro es
// configuración de la tableta. El servidor sigue siendo la fuente de verdad (valida premio y existencias).
export interface Premio {
  codigo: string;
  descripcion: string;
  puntos: number;
}

export const CENTRO = "CS-PEI";

export const CATALOGO: Premio[] = [
  { codigo: "PR-101", descripcion: "Licuadora de 3 velocidades", puntos: 2400 },
  { codigo: "PR-205", descripcion: "Juego de toallas x 4", puntos: 900 },
  { codigo: "PR-318", descripcion: "Set de maquillaje de viaje", puntos: 600 },
  { codigo: "PR-422", descripcion: "Bono de flete en el pedido de C-18", puntos: 150 },
];
