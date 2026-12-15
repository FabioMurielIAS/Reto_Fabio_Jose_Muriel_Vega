import { useCallback, useState, type FormEvent } from "react";
import { crearSesion, type Saldo } from "./api";
import { CENTRO } from "./catalogo";
import { ConsultaSaldo } from "./componentes/ConsultaSaldo";
import { FormRedencion } from "./componentes/FormRedencion";
import { Icono } from "./componentes/Icono";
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
    <>
      <header className="barra">
        <div className="barra-contenido">
          <div className="marca">
            <span className="marca-logo" aria-hidden="true">L</span>
            <h1>Puntos Lumina</h1>
          </div>
          <div className="barra-acciones">
            <span className="chip chip-claro"><Icono nombre="centro" className="icono-sm" />{CENTRO}</span>
            {sesion && (
              <>
                <span className="chip chip-claro">
                  <Icono nombre="usuario" className="icono-sm" />
                  {sesion.rol === "ASESORA" ? sesion.usuario : `Auxiliar · ${sesion.usuario}`}
                </span>
                <button type="button" className="boton-barra" onClick={cerrarSesion}>
                  <Icono nombre="salir" className="icono-sm" />Salir
                </button>
              </>
            )}
          </div>
        </div>
      </header>

      <main>
        {avisando && (
          <div role="alertdialog" aria-modal="false" aria-labelledby="aviso-titulo" className="aviso-sesion">
            <Icono nombre="reloj" />
            <p id="aviso-titulo">Tu sesión se cerrará pronto por seguridad. ¿Sigues aquí?</p>
            <button type="button" autoFocus>Sí, sigo aquí</button>
          </div>
        )}

        {!sesion && <Ingreso alIngresar={setSesion} />}
        {sesion?.rol === "ASESORA" && <PantallaAsesora sesion={sesion} alVencer={cerrarSesion} />}
        {sesion?.rol === "AUXILIAR_CENTRO" && <PantallaAuxiliar sesion={sesion} alVencer={cerrarSesion} />}
      </main>
    </>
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
    <div className="ingreso">
      <div className="bienvenida">
        <p className="sobretitulo">Centro de servicio {CENTRO}</p>
        <p className="bienvenida-titulo">Consulta tus puntos y redime tus premios aquí mismo.</p>
        <p>Tus datos no se guardan en esta tableta: la sesión se cierra sola al minuto sin uso.</p>
      </div>

      <form onSubmit={alEnviar} noValidate className="tarjeta" aria-labelledby="ingreso-titulo">
        <h2 id="ingreso-titulo">Ingresar <span className="etiqueta">sesión simulada</span></h2>
        <fieldset>
          <legend>Soy</legend>
          <div className="opciones">
            <label className="opcion">
              <input type="radio" name="rol" checked={rol === "ASESORA"} onChange={() => setRol("ASESORA")} />
              <Icono nombre="usuario" className="icono-lg" /> Asesora
            </label>
            <label className="opcion">
              <input type="radio" name="rol" checked={rol === "AUXILIAR_CENTRO"} onChange={() => setRol("AUXILIAR_CENTRO")} />
              <Icono nombre="centro" className="icono-lg" /> Auxiliar del centro
            </label>
          </div>
        </fieldset>
        <label htmlFor="ingreso-codigo">{rol === "ASESORA" ? "Tu código de asesora" : "Tu usuario"}</label>
        <input id="ingreso-codigo" value={codigo} onChange={(e) => setCodigo(e.target.value)} autoComplete="off"
          placeholder={rol === "ASESORA" ? "AS-00000" : ""}
          aria-invalid={error ? true : undefined} aria-describedby={error ? "ingreso-error" : undefined} />
        {error && <p id="ingreso-error" className="error" role="alert">{error}</p>}
        <button type="submit" className="boton-principal">Ingresar</button>
      </form>
    </div>
  );
}

function PantallaAsesora({ sesion, alVencer }: { sesion: Sesion; alVencer: () => void }) {
  const [version, setVersion] = useState(0);
  const [disponible, setDisponible] = useState<number | null>(null);
  const alCargar = useCallback((s: Saldo) => setDisponible(s.disponible), []);
  return (
    <div className="tablero">
      <ConsultaSaldo token={sesion.token} codigo={sesion.usuario} version={version} alVencerSesion={alVencer} alCargar={alCargar} />
      <FormRedencion token={sesion.token} disponible={disponible} alRegistrar={() => setVersion((v) => v + 1)} alVencerSesion={alVencer} />
    </div>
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
    <div className="tablero">
      <form onSubmit={alEnviar} noValidate className="tarjeta" aria-labelledby="aux-titulo">
        <h2 id="aux-titulo"><Icono nombre="buscar" />Consultar saldo de una asesora</h2>
        <label htmlFor="aux-codigo">Código de la asesora</label>
        <input id="aux-codigo" value={codigo} onChange={(e) => setCodigo(e.target.value)} autoComplete="off"
          placeholder="AS-00000"
          aria-invalid={error ? true : undefined} aria-describedby={error ? "aux-error" : undefined} />
        {error && <p id="aux-error" className="error">{error}</p>}
        <button type="submit" className="boton-principal">Consultar</button>
      </form>
      {consultado
        ? <ConsultaSaldo key={consultado} token={sesion.token} codigo={consultado} alVencerSesion={alVencer} titulo="Saldo de la asesora" />
        : <div className="tarjeta vacio"><Icono nombre="usuario" className="icono-lg" /><p>Escribe el código de una asesora de {CENTRO} para ver su saldo.</p></div>}
    </div>
  );
}
