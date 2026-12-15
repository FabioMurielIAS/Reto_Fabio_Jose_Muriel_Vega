import type { Saldo } from "../api";
import { formatoFecha, formatoPuntos } from "../formato";
import { Icono } from "./Icono";

/** Saldo de la asesora: disponible, en tránsito (con fecha de uso) y por vencer (con fecha). */
export function VistaSaldo({ saldo, codigo, titulo = "Tus puntos" }: { saldo: Saldo; codigo?: string; titulo?: string }) {
  return (
    <section aria-labelledby="titulo-saldo" className="tarjeta saldo">
      <div className="saldo-hero">
        <div className="saldo-hero-cabecera">
          <h2 id="titulo-saldo">{titulo}</h2>
          {codigo && <span className="chip chip-hero">{codigo}</span>}
        </div>
        <p className="disponible">
          <span>Disponibles para redimir</span>
          <strong>{formatoPuntos(saldo.disponible)}</strong>
        </p>
      </div>

      <div className="saldo-detalle">
        <div className="grupo grupo-transito">
          <h3><Icono nombre="camino" />En tránsito</h3>
          {saldo.en_transito.length === 0 ? (
            <p className="nada">Sin puntos en tránsito.</p>
          ) : (
            <ul>
              {saldo.en_transito.map((l) => (
                <li key={l.lote}>
                  <span>{formatoPuntos(l.puntos)}: podrás usarlos desde el {formatoFecha(l.disponible_desde)}</span>
                </li>
              ))}
            </ul>
          )}
        </div>

        <div className="grupo grupo-vence">
          <h3><Icono nombre="reloj" />Por vencer</h3>
          {saldo.por_vencer.length === 0 ? (
            <p className="nada">Sin puntos por vencer.</p>
          ) : (
            <ul>
              {saldo.por_vencer.map((l) => (
                <li key={l.lote}>
                  <span>{formatoPuntos(l.puntos)}: vencen el {formatoFecha(l.vence)}</span>
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>
    </section>
  );
}
