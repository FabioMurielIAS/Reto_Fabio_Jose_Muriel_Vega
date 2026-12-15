import { useEffect, useRef, useState } from "react";

const EVENTOS = ["pointerdown", "keydown", "wheel", "touchstart"] as const;

/**
 * Política de seguridad: la sesión se cierra tras `limiteMs` sin actividad. Avisa `avisoMs` antes (WCAG 2.2.1,
 * Timing Adjustable): la asesora puede extender con un toque, sin perder lo que estaba eligiendo.
 */
export function useInactividad(activa: boolean, alExpirar: () => void, limiteMs = 60_000, avisoMs = 20_000) {
  const [avisando, setAvisando] = useState(false);
  const temporizadores = useRef<number[]>([]);

  useEffect(() => {
    if (!activa) return;
    const limpiar = () => temporizadores.current.forEach(clearTimeout);
    const reiniciar = () => {
      limpiar();
      setAvisando(false);
      temporizadores.current = [
        window.setTimeout(() => setAvisando(true), limiteMs - avisoMs),
        window.setTimeout(alExpirar, limiteMs),
      ];
    };
    reiniciar();
    EVENTOS.forEach((e) => window.addEventListener(e, reiniciar));
    return () => {
      limpiar();
      EVENTOS.forEach((e) => window.removeEventListener(e, reiniciar));
    };
  }, [activa, alExpirar, limiteMs, avisoMs]);

  return avisando;
}
