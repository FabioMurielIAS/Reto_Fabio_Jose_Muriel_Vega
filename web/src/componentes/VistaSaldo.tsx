import type { Saldo } from "../api";
import { formatoFecha, formatoPuntos } from "../formato";

/** Saldo de la asesora: disponible, en tránsito (con fecha de uso) y por vencer (con fecha). */
export function VistaSaldo({ saldo }: { saldo: Saldo }) {
  return (
    <section aria-labelledby="titulo-saldo" className="tarjeta">
      <h2 id="titulo-saldo">Tus puntos</h2>
      <p className="disponible">
        <span>Disponibles para redimir</span>
        <strong>{formatoPuntos(saldo.disponible)}</strong>
      </p>

      <h3>En tránsito</h3>
      {saldo.en_transito.length === 0 ? (
        <p>No tienes puntos en tránsito.</p>
      ) : (
        <ul>
          {saldo.en_transito.map((l) => (
            <li key={l.lote}>
              {formatoPuntos(l.puntos)}: podrás usarlos desde el {formatoFecha(l.disponible_desde)}
            </li>
          ))}
        </ul>
      )}

      <h3>Por vencer</h3>
      {saldo.por_vencer.length === 0 ? (
        <p>No tienes puntos por vencer.</p>
      ) : (
        <ul>
          {saldo.por_vencer.map((l) => (
            <li key={l.lote}>
              {formatoPuntos(l.puntos)}: vencen el {formatoFecha(l.vence)}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
