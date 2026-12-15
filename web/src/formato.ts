const fecha = new Intl.DateTimeFormat("es-CO", { dateStyle: "long", timeStyle: "short", timeZone: "America/Bogota" });
const numero = new Intl.NumberFormat("es-CO");

export const formatoFecha = (iso: string) => fecha.format(new Date(iso));
export const formatoPuntos = (n: number) => `${numero.format(n)} puntos`;
