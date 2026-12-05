import { describe, it, expect } from "vitest";
import { fitPlacement, parseLayout } from "./layout";
describe("free placement", () => {
    it("keeps dragged and resized modules within the current width", () => {
        expect(fitPlacement({ x: 900, y: -5, w: 300, h: 20 }, 600)).toEqual({
            x: 300,
            y: 0,
            w: 300,
            h: 220,
        });
    });
    it("recovers malformed persisted layouts", () => {
        expect(parseLayout("{broken")).toEqual({});
        expect(parseLayout("[]")).toEqual({});
        expect(parseLayout('{"cpu":null}')).toEqual({});
    });
    it("adapts desktop-sized modules to a smaller tablet viewport", () => {
        const r = fitPlacement({ x: 700, w: 500, h: 400, y: 50 }, 320);
        expect(r.x).toBe(0);
        expect(r.w).toBe(320);
        expect(r.y).toBe(50);
    });
    it("rejects non-finite coordinates and survives a JSON round trip", () => {
        const r = fitPlacement({ x: NaN, y: Infinity, w: NaN, h: NaN }, 800);
        expect(r).toEqual({ x: 0, y: 0, w: 240, h: 360 });
        expect(parseLayout(JSON.stringify({ cpu: r })).cpu).toEqual(r);
    });
});
