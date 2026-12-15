import { useCallback, useState, type FormEvent } from "react";
import { crearSesion, type Saldo } from "./api";
import { CENTRO } from "./catalogo";
import { ConsultaSaldo } from "./componentes/ConsultaSaldo";
import { FormRedencion } from "./componentes/FormRedencion";
import { useInactividad } from "./useInactividad";
import { validarCodigoAsesora } from "./validacion";

type Rol = "ASESORA" | "AUXILIAR_CENTRO";
interface Sesion { token: string; usuario: string; rol: Rol }

/**
 * La sesión vive SOLO en memoria (estado de React): nada en localStorage, sessionStorage ni cookies.
 * Al cerrarse, se descarta el estado y se reemplaza la entrada del historial: no queda ningún dato de la asesora.
 */
export function App() {
  const [sesion, setSesion] = useState<Sesion | null>(null);

  const cerrarSesion = useCallback(() => {
    setSesion(null);
    window.history.replaceState(null, "", "/");
  }, []);

  const avisando = useInactividad(sesion !== null, cerrarSesion);

  return (
    <main>
      <header>
        <h1>Puntos Lumina</h1>
        {sesion && (
          <button type="button" className="secundario" onClick={cerrarSesion}>Salir</button>
        )}
      </header>

      {avisando && (
        <div role="alertdialog" aria-modal="false" aria-labelledby="aviso-titulo" className="aviso-sesion">
          <p id="aviso-titulo">Tu sesión se cerrará pronto por seguridad. ¿Sigues aquí?</p>
          <button type="button" autoFocus>Sí, sigo aquí</button>
        </div>
      )}

      {!sesion && <Ingreso alIngresar={setSesion} />}
      {sesion?.rol === "ASESORA" && <PantallaAsesora sesion={sesion} alVencer={cerrarSesion} />}
      {sesion?.rol === "AUXILIAR_CENTRO" && <PantallaAuxiliar sesion={sesion} alVencer={cerrarSesion} />}
    </main>
  );
}

function Ingreso({ alIngresar }: { alIngresar: (s: Sesion) => void }) {
  const [codigo, setCodigo] = useState("");
  const [rol, setRol] = useState<Rol>("ASESORA");
  const [error, setError] = useState<string | null>(null);

  async function alEnviar(e: FormEvent) {
    e.preventDefault();
    const usuario = codigo.trim().toUpperCase();
    const invalido = rol === "ASESORA" ? validarCodigoAsesora(usuario) : usuario ? null : "Escribe tu usuario.";
    if (invalido) return setError(invalido);
    const token = await crearSesion(usuario, rol, CENTRO);
    if (!token) return setError("No pudimos iniciar la sesión. Intenta de nuevo o pide ayuda al auxiliar.");
    alIngresar({ token, usuario, rol });
  }

  return (
    <form onSubmit={alEnviar} noValidate className="tarjeta" aria-labelledby="ingreso-titulo">
      <h2 id="ingreso-titulo">Ingresar (sesión simulada)</h2>
      <fieldset>
        <legend>Soy</legend>
        <label><input type="radio" name="rol" checked={rol === "ASESORA"} onChange={() => setRol("ASESORA")} /> Asesora</label>
        <label><input type="radio" name="rol" checked={rol === "AUXILIAR_CENTRO"} onChange={() => setRol("AUXILIAR_CENTRO")} /> Auxiliar del centro</label>
      </fieldset>
      <label htmlFor="ingreso-codigo">{rol === "ASESORA" ? "Tu código de asesora" : "Tu usuario"}</label>
      <input id="ingreso-codigo" value={codigo} onChange={(e) => setCodigo(e.target.value)} autoComplete="off"
        aria-invalid={error ? true : undefined} aria-describedby={error ? "ingreso-error" : undefined} />
      {error && <p id="ingreso-error" className="error" role="alert">{error}</p>}
      <button type="submit">Ingresar</button>
    </form>
  );
}

function PantallaAsesora({ sesion, alVencer }: { sesion: Sesion; alVencer: () => void }) {
  const [version, setVersion] = useState(0);
  const [disponible, setDisponible] = useState<number | null>(null);
  const alCargar = useCallback((s: Saldo) => setDisponible(s.disponible), []);
  return (
    <>
      <ConsultaSaldo token={sesion.token} codigo={sesion.usuario} version={version} alVencerSesion={alVencer} alCargar={alCargar} />
      <FormRedencion token={sesion.token} disponible={disponible} alRegistrar={() => setVersion((v) => v + 1)} alVencerSesion={alVencer} />
    </>
  );
}

/** El auxiliar solo consulta saldos de asesoras de su centro; no redime. */
function PantallaAuxiliar({ sesion, alVencer }: { sesion: Sesion; alVencer: () => void }) {
  const [codigo, setCodigo] = useState("");
  const [consultado, setConsultado] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  function alEnviar(e: FormEvent) {
    e.preventDefault();
    const normalizado = codigo.trim().toUpperCase();
    const invalido = validarCodigoAsesora(normalizado);
    setError(invalido);
    setConsultado(invalido ? null : normalizado);
  }

  return (
    <>
      <form onSubmit={alEnviar} noValidate className="tarjeta" aria-labelledby="aux-titulo">
        <h2 id="aux-titulo">Consultar saldo de una asesora</h2>
        <label htmlFor="aux-codigo">Código de la asesora</label>
        <input id="aux-codigo" value={codigo} onChange={(e) => setCodigo(e.target.value)} autoComplete="off"
          aria-invalid={error ? true : undefined} aria-describedby={error ? "aux-error" : undefined} />
        {error && <p id="aux-error" className="error">{error}</p>}
        <button type="submit">Consultar</button>
      </form>
      {consultado && <ConsultaSaldo key={consultado} token={sesion.token} codigo={consultado} alVencerSesion={alVencer} />}
    </>
  );
}
