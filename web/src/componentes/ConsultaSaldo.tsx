import { useCallback, useEffect, useState } from "react";
import { consultarSaldo, type ResultadoSaldo, type Saldo } from "../api";
import { Icono } from "./Icono";
import { VistaSaldo } from "./VistaSaldo";

interface Props {
  token: string;
  codigo: string;
  version?: number;
  alVencerSesion: () => void;
  alCargar?: (saldo: Saldo) => void;
  titulo?: string;
}

/** Carga el saldo. Si falla, lo dice y ofrece reintentar: nunca muestra 0 ni bloquea sin explicar (incidente 16-nov). */
export function ConsultaSaldo({ token, codigo, version = 0, alVencerSesion, alCargar, titulo }: Props) {
  const [estado, setEstado] = useState<ResultadoSaldo | "cargando">("cargando");

  const cargar = useCallback(async () => {
    setEstado("cargando");
    const r = await consultarSaldo(token, codigo);
    if (r.tipo === "sesion-vencida") alVencerSesion();
    if (r.tipo === "ok") alCargar?.(r.saldo);
    setEstado(r);
  }, [token, codigo, alVencerSesion, alCargar]);

  useEffect(() => {
    void cargar();
  }, [cargar, version]);

  if (estado === "cargando") return <p role="status" className="tarjeta cargando">Consultando tus puntos…</p>;
  if (estado.tipo === "ok") return <VistaSaldo saldo={estado.saldo} codigo={codigo} titulo={titulo} />;
  if (estado.tipo === "no-encontrada") {
    return <p role="alert" className="aviso-error tarjeta">No encontramos una asesora de este centro con el código {codigo}. Revisa el código.</p>;
  }
  return (
    <div role="alert" className="aviso-error tarjeta">
      <Icono nombre="alerta" />
      <p>No pudimos consultar el saldo en este momento. Tus puntos están a salvo: no se ha borrado nada.</p>
      <button type="button" onClick={() => void cargar()}>Reintentar</button>
    </div>
  );
}
