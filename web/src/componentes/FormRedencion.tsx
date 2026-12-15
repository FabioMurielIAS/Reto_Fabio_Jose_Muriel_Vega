import { useId, useRef, useState, type FormEvent } from "react";
import { redimir, type Redencion } from "../api";
import { CATALOGO } from "../catalogo";
import { formatoPuntos } from "../formato";
import { CANTIDAD_MAXIMA, CANTIDAD_MINIMA, validarRedencion, type ErrorCampo } from "../validacion";

interface Props {
  token: string;
  disponible: number | null;
  alRegistrar: () => void;
  alVencerSesion: () => void;
}

interface Intento { clave: string; premio: string; cantidad: number }

/**
 * Formulario de redención. Idempotencia: cada intento recibe UNA clave (UUID). Si el envío queda incierto (red o 5xx),
 * el formulario se bloquea y solo se puede "Reintentar" con la MISMA clave: así un fallo nunca produce una redención doble.
 */
export function FormRedencion({ token, disponible, alRegistrar, alVencerSesion }: Props) {
  const id = useId();
  const [premio, setPremio] = useState("");
  const [cantidad, setCantidad] = useState("1");
  const [errores, setErrores] = useState<ErrorCampo[]>([]);
  const [conflicto, setConflicto] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [incierto, setIncierto] = useState<Intento | null>(null);
  const [registrada, setRegistrada] = useState<Redencion | null>(null);
  const resultadoRef = useRef<HTMLDivElement>(null);
  const premioRef = useRef<HTMLSelectElement>(null);
  const cantidadRef = useRef<HTMLInputElement>(null);

  const elegido = CATALOGO.find((p) => p.codigo === premio);
  const cantidadNumero = Number(cantidad);
  const total = elegido && Number.isInteger(cantidadNumero) ? elegido.puntos * cantidadNumero : null;
  const errorDe = (campo: string) => errores.find((e) => e.campo === campo)?.mensaje;

  async function enviar(intento: Intento) {
    setEnviando(true);
    setConflicto(null);
    const r = await redimir(token, intento.premio, intento.cantidad, intento.clave);
    setEnviando(false);

    if (r.tipo === "incierto") {
      setIncierto(intento); // misma clave para el reintento
      return;
    }
    setIncierto(null);
    if (r.tipo === "creada") {
      setRegistrada(r.redencion);
      setPremio("");
      setCantidad("1");
      alRegistrar();
      queueMicrotask(() => resultadoRef.current?.focus());
    } else if (r.tipo === "invalida") {
      setErrores(r.errores);
      (r.errores.some((e) => e.campo === "premio") ? premioRef : cantidadRef).current?.focus();
    } else if (r.tipo === "conflicto") {
      setConflicto(r.mensaje);
    } else {
      alVencerSesion();
    }
  }

  function alEnviar(e: FormEvent) {
    e.preventDefault();
    if (enviando || incierto) return;
    setRegistrada(null);
    const encontrados = validarRedencion(premio, cantidad);
    setErrores(encontrados);
    if (encontrados.length > 0) {
      (encontrados[0].campo === "premio" ? premioRef : cantidadRef).current?.focus();
      return;
    }
    void enviar({ clave: crypto.randomUUID(), premio, cantidad: Number(cantidad) });
  }

  return (
    <section aria-labelledby={`${id}-titulo`} className="tarjeta">
      <h2 id={`${id}-titulo`}>Redimir un premio</h2>
      <form onSubmit={alEnviar} noValidate>
        <fieldset disabled={enviando || incierto !== null}>
          <label htmlFor={`${id}-premio`}>Premio</label>
          <select
            id={`${id}-premio`}
            ref={premioRef}
            value={premio}
            onChange={(e) => setPremio(e.target.value)}
            aria-invalid={errorDe("premio") ? true : undefined}
            aria-describedby={errorDe("premio") ? `${id}-premio-error` : undefined}
          >
            <option value="">Elige un premio</option>
            {CATALOGO.map((p) => (
              <option key={p.codigo} value={p.codigo}>
                {p.descripcion}: {formatoPuntos(p.puntos)} cada uno
              </option>
            ))}
          </select>
          {errorDe("premio") && <p id={`${id}-premio-error`} className="error">{errorDe("premio")}</p>}

          <label htmlFor={`${id}-cantidad`}>Cantidad (de {CANTIDAD_MINIMA} a {CANTIDAD_MAXIMA})</label>
          <input
            id={`${id}-cantidad`}
            ref={cantidadRef}
            type="number"
            inputMode="numeric"
            min={CANTIDAD_MINIMA}
            max={CANTIDAD_MAXIMA}
            step={1}
            value={cantidad}
            onChange={(e) => setCantidad(e.target.value)}
            aria-invalid={errorDe("cantidad") ? true : undefined}
            aria-describedby={errorDe("cantidad") ? `${id}-cantidad-error` : undefined}
          />
          {errorDe("cantidad") && <p id={`${id}-cantidad-error`} className="error">{errorDe("cantidad")}</p>}

          <p aria-live="polite">
            Total: <strong>{total !== null ? formatoPuntos(total) : "elige premio y cantidad"}</strong>
            {total !== null && disponible !== null && total > disponible && " (más de lo que tienes disponible)"}
          </p>

          <button type="submit">{enviando ? "Registrando…" : "Redimir"}</button>
        </fieldset>
      </form>

      {incierto && (
        <div role="alert" className="aviso-error">
          <p>No pudimos confirmar si tu redención quedó registrada. Pulsa Reintentar: no se registrará dos veces.</p>
          <button type="button" onClick={() => void enviar(incierto)} disabled={enviando}>Reintentar</button>
        </div>
      )}
      {conflicto && <p role="alert" className="aviso-error">{conflicto}</p>}

      {registrada && (
        <div ref={resultadoRef} tabIndex={-1} role="status" className="exito">
          <h3>¡Redención registrada!</h3>
          <p>Número de redención: <strong>{registrada.id}</strong></p>
          <p>Puntos usados: <strong>{formatoPuntos(registrada.puntos)}</strong></p>
          <p>Saldo restante: <strong>{formatoPuntos(registrada.saldo_disponible)}</strong></p>
        </div>
      )}
    </section>
  );
}
