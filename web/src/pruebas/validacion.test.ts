import { describe, expect, it } from "vitest";
import { validarCodigoAsesora, validarRedencion } from "../validacion";

describe("validarRedencion (mismas reglas que el servidor)", () => {
  it.each(["0", "4", "1.5", "", "dos", "-1"])("rechaza la cantidad %j", (cantidad) => {
    expect(validarRedencion("PR-205", cantidad).map((e) => e.campo)).toEqual(["cantidad"]);
  });

  it.each(["1", "2", "3"])("acepta la cantidad %s", (cantidad) => {
    expect(validarRedencion("PR-205", cantidad)).toEqual([]);
  });

  it("rechaza premios fuera del catálogo vigente", () => {
    expect(validarRedencion("PR-133", "1").map((e) => e.campo)).toEqual(["premio"]);
    expect(validarRedencion("", "1").map((e) => e.campo)).toEqual(["premio"]);
  });

  it("valida el formato del código de asesora", () => {
    expect(validarCodigoAsesora("AS-10233")).toBeNull();
    expect(validarCodigoAsesora("10233")).not.toBeNull();
  });
});
