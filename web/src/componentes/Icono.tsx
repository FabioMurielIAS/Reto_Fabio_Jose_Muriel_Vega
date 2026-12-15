// Íconos de trazo (24×24), decorativos: siempre aria-hidden. El significado lo da el texto que los acompaña.
const trazos = {
  usuario: <><circle cx="12" cy="8" r="4.5" /><path d="M20 21a8 8 0 0 0-16 0" /></>,
  centro: <><path d="M3 21h18" /><path d="M5 21V8l7-4.5L19 8v13" /><path d="M9.5 21v-5.5h5V21" /></>,
  regalo: <><rect x="3" y="8" width="18" height="4" rx="1" /><path d="M12 8v13" /><path d="M19 12v7a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-7" /><path d="M7.5 8a2.5 2.5 0 0 1 0-5C10 3 12 8 12 8s2-5 4.5-5a2.5 2.5 0 0 1 0 5" /></>,
  reloj: <><circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /></>,
  camino: <><path d="M5 21h14" /><path d="M5 3h14" /><path d="M17 21v-4a2 2 0 0 0-.6-1.4L12 12l-4.4 3.6A2 2 0 0 0 7 17v4" /><path d="M7 3v4a2 2 0 0 0 .6 1.4L12 12l4.4-3.6A2 2 0 0 0 17 7V3" /></>,
  ok: <><circle cx="12" cy="12" r="9" /><path d="m8.5 12 2.5 2.5 4.5-5" /></>,
  alerta: <><path d="M10.3 4.2 2.6 17.5A2 2 0 0 0 4.3 20.5h15.4a2 2 0 0 0 1.7-3L13.7 4.2a2 2 0 0 0-3.4 0Z" /><path d="M12 9.5v4" /><path d="M12 17h.01" /></>,
  salir: <><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" /><path d="m16 17 5-5-5-5" /><path d="M21 12H9" /></>,
  buscar: <><circle cx="11" cy="11" r="7" /><path d="m20 20-4-4" /></>,
  menos: <path d="M5 12h14" />,
  mas: <><path d="M5 12h14" /><path d="M12 5v14" /></>,
};

export type NombreIcono = keyof typeof trazos;

export function Icono({ nombre, className }: { nombre: NombreIcono; className?: string }) {
  return (
    <svg className={className ?? "icono"} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}
      strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
      {trazos[nombre]}
    </svg>
  );
}
