import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { FormRedencion } from "../componentes/FormRedencion";
import { json, simularFetch } from "./respuestas";

const REDENCION = {
  id: "RD-000003", asesora: "AS-10233", centro: "CS-PEI", premio: "PR-205", cantidad: 2, puntos: 1800,
  consumos: [], saldo_disponible: 300, fecha_hora: "2026-11-19T08:14:00-05:00",
};

function renderizar() {
  const alRegistrar = vi.fn();
  render(<FormRedencion token="t" disponible={2100} alRegistrar={alRegistrar} alVencerSesion={vi.fn()} />);
  return { alRegistrar, usuario: userEvent.setup() };
}

async function llenar(usuario: ReturnType<typeof userEvent.setup>, premio: string, cantidad: string) {
  await usuario.selectOptions(screen.getByLabelText("Premio"), premio);
  const campo = screen.getByLabelText(/Cantidad/);
  await usuario.clear(campo);
  await usuario.type(campo, cantidad);
}

describe("FormRedencion", () => {
  it("muestra el total en puntos", async () => {
    simularFetch(() => json(201, REDENCION));
    const { usuario } = renderizar();
    await llenar(usuario, "PR-205", "2");
    expect(screen.getByText("1.800 puntos")).toBeInTheDocument();
  });

  it("valida en el cliente, asocia el error al campo y no llama a la API", async () => {
    const fetch = simularFetch(() => json(201, REDENCION));
    const { usuario } = renderizar();
    await llenar(usuario, "PR-205", "4");
    await usuario.click(screen.getByRole("button", { name: "Redimir" }));

    const cantidad = screen.getByLabelText(/Cantidad/);
    expect(cantidad).toHaveAttribute("aria-invalid", "true");
    expect(cantidad).toHaveAccessibleDescription("La cantidad debe ser un número entero de 1 a 3.");
    expect(cantidad).toHaveFocus();
    expect(fetch).not.toHaveBeenCalled();
  });

  it("al registrar muestra el número de redención, los puntos usados y el saldo restante", async () => {
    simularFetch(() => json(201, REDENCION));
    const { usuario, alRegistrar } = renderizar();
    await llenar(usuario, "PR-205", "2");
    await usuario.click(screen.getByRole("button", { name: "Redimir" }));

    expect(await screen.findByText("RD-000003")).toBeInTheDocument();
    expect(screen.getByText("1.800 puntos")).toBeInTheDocument();
    expect(screen.getByText("300 puntos")).toBeInTheDocument();
    expect(alRegistrar).toHaveBeenCalledOnce();
  });

  it("si el envío falla, bloquea el formulario y reintenta con la MISMA clave de idempotencia", async () => {
    let llamadas = 0;
    const fetch = simularFetch(() => (++llamadas === 1 ? Promise.reject(new TypeError("red caída")) : json(201, REDENCION)));
    const { usuario } = renderizar();
    await llenar(usuario, "PR-205", "2");
    await usuario.click(screen.getByRole("button", { name: "Redimir" }));

    expect(await screen.findByText(/no se registrará dos veces/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Redimir" })).toBeDisabled();

    await usuario.click(screen.getByRole("button", { name: "Reintentar" }));
    expect(await screen.findByText("RD-000003")).toBeInTheDocument();

    const claves = fetch.mock.calls.map(([, init]) => new Headers(init?.headers).get("Idempotency-Key"));
    expect(claves).toHaveLength(2);
    expect(claves[0]).toMatch(/^[0-9a-f-]{36}$/);
    expect(claves[1]).toBe(claves[0]);
  });

  it("una redención nueva usa una clave nueva", async () => {
    const fetch = simularFetch(() => json(201, REDENCION));
    const { usuario } = renderizar();
    for (let i = 0; i < 2; i++) {
      await llenar(usuario, "PR-422", "1");
      await usuario.click(screen.getByRole("button", { name: "Redimir" }));
      await screen.findByText("RD-000003");
    }
    const claves = fetch.mock.calls.map(([, init]) => new Headers(init?.headers).get("Idempotency-Key"));
    expect(new Set(claves).size).toBe(2);
  });

  it("muestra el mensaje del 409 que dice qué hacer", async () => {
    simularFetch(() => json(409, { codigo: "SIN_EXISTENCIAS", mensaje: "No quedan 1 unidad(es) de PR-318 en este centro; elige otro premio o una cantidad menor." }));
    const { usuario } = renderizar();
    await llenar(usuario, "PR-318", "1");
    await usuario.click(screen.getByRole("button", { name: "Redimir" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("elige otro premio");
  });

  it("muestra los errores 400 del servidor en su campo", async () => {
    simularFetch(() => json(400, { errores: [{ campo: "premio", mensaje: "El premio PR-205 no está en el catálogo vigente de CS-PEI." }] }));
    const { usuario } = renderizar();
    await llenar(usuario, "PR-205", "1");
    await usuario.click(screen.getByRole("button", { name: "Redimir" }));
    expect(await screen.findByText(/no está en el catálogo vigente/)).toBeInTheDocument();
    expect(screen.getByLabelText("Premio")).toHaveAttribute("aria-invalid", "true");
  });
});
