export interface Placement {
    x: number;
    y: number;
    w: number;
    h: number;
}
export function fitPlacement(
    raw: Partial<Placement>,
    width: number,
): Placement {
    const finite = (v: unknown, fallback: number) =>
        typeof v === "number" && Number.isFinite(v) ? v : fallback;
    const available = Math.max(160, width);
    const w = Math.min(available, Math.max(180, finite(raw.w, 240)));
    const h = Math.min(1200, Math.max(220, finite(raw.h, 360)));
    return {
        w,
        h,
        x: Math.min(Math.max(0, available - w), Math.max(0, finite(raw.x, 0))),
        y: Math.min(4000, Math.max(0, finite(raw.y, 0))),
    };
}
export function parseLayout(raw: string | null): Record<string, Placement> {
    try {
        const data = JSON.parse(raw || "{}");
        if (!data || typeof data !== "object" || Array.isArray(data)) return {};
        return Object.fromEntries(
            Object.entries(data)
                .filter(([, v]) => v && typeof v === "object")
                .map(([key, v]) => [key, fitPlacement(v as Placement, 10000)]),
        );
    } catch {
        return {};
    }
}
