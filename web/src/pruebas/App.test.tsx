import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import axe from "axe-core";
import { afterEach, describe, expect, it, vi } from "vitest";
import { App } from "../App";
import { json, SALDO_AS10233, simularFetch } from "./respuestas";

async function ingresarComo(codigo: string, auxiliar = false) {
  const usuario = userEvent.setup(vi.isFakeTimers() ? { advanceTimers: vi.advanceTimersByTime } : {});
  render(<App />);
  if (auxiliar) await usuario.click(screen.getByLabelText(/Auxiliar del centro/));
  await usuario.type(screen.getByRole("textbox"), codigo);
  await usuario.click(screen.getByRole("button", { name: "Ingresar" }));
  return usuario;
}

/** axe en jsdom: sin motor de diseño, el contraste de color no se puede evaluar aquí (se revisa en el navegador). */
async function violaciones(contenedor: Element) {
  const r = await axe.run(contenedor, { rules: { "color-contrast": { enabled: false } } });
  return r.violations.map((v) => `${v.id}: ${v.help}`);
}

afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

describe("Pantalla de la tableta", () => {
  it("si la consulta del saldo falla, lo dice y NUNCA muestra 0 puntos (incidente 16-nov)", async () => {
    simularFetch((url) => (url.startsWith("/dev") ? json(200, { token: "t" }) : new Response(null, { status: 504 })));
    await ingresarComo("AS-08817");

    expect(await screen.findByText(/Tus puntos están a salvo/)).toBeInTheDocument();
    expect(screen.queryByText(/^0 puntos$/)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reintentar" })).toBeEnabled();
  });

  it("muestra disponible, en tránsito con fecha y por vencer con fecha", async () => {
    simularFetch((url) => (url.startsWith("/dev") ? json(200, { token: "t" }) : json(200, SALDO_AS10233)));
    await ingresarComo("AS-10233");

    expect(await screen.findByText("2.100 puntos")).toBeInTheDocument();
    expect(screen.getByText(/700 puntos: podrás usarlos desde el 20 de noviembre de 2026/)).toBeInTheDocument();
    expect(screen.getByText(/1.300 puntos: vencen el 29 de noviembre de 2026/)).toBeInTheDocument();
  });

  it("tras 60 s sin actividad avisa, cierra la sesión y no deja datos en el DOM ni en el almacenamiento", async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    simularFetch((url) => (url.startsWith("/dev") ? json(200, { token: "t" }) : json(200, SALDO_AS10233)));
    await ingresarComo("AS-10233");
    await screen.findByText("2.100 puntos");

    await act(async () => vi.advanceTimersByTime(41_000));
    expect(screen.getByRole("alertdialog")).toHaveTextContent("¿Sigues aquí?");

    await act(async () => vi.advanceTimersByTime(20_000));
    expect(screen.queryByText("2.100 puntos")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Ingresar" })).toBeInTheDocument();
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
    expect(document.cookie).toBe("");
  });

  it("el auxiliar consulta por código y no ve el formulario de redención", async () => {
    simularFetch((url) => (url.startsWith("/dev") ? json(200, { token: "t" }) : json(200, SALDO_AS10233)));
    const usuario = await ingresarComo("AUX-PEI-01", true);

    await usuario.type(await screen.findByLabelText("Código de la asesora"), "AS-10233");
    await usuario.click(screen.getByRole("button", { name: "Consultar" }));

    expect(await screen.findByText("2.100 puntos")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Redimir" })).not.toBeInTheDocument();
  });
});

describe("Revisión automática de accesibilidad (axe)", () => {
  it("la pantalla de ingreso no tiene violaciones", async () => {
    const { container } = render(<App />);
    expect(await violaciones(container)).toEqual([]);
  });

  it("la pantalla de la asesora (saldo y formulario) no tiene violaciones", async () => {
    simularFetch((url) => (url.startsWith("/dev") ? json(200, { token: "t" }) : json(200, SALDO_AS10233)));
    await ingresarComo("AS-10233");
    await screen.findByText("2.100 puntos");
    expect(await violaciones(document.body)).toEqual([]);
  });
});
