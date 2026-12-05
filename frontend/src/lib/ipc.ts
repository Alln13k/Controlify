import type { Settings } from "./types";
import { DEFAULT_CUSTOM, parseCustomTheme, PRESETS } from "./themes";
import { command } from "./bridge";
const defaults: Settings = {
    theme: "system",
    appTheme: "graphite",
    customTheme: JSON.stringify(DEFAULT_CUSTOM),
    reduceTransparency: false,
    windowControls: "mac",
};
export function readSettings(): Settings {
    try {
        const s = JSON.parse(
            localStorage.getItem("controlify.appearance") || "{}",
        );
        return {
            ...defaults,
            theme: ["system", "light", "dark"].includes(s.theme)
                ? s.theme
                : "system",
            appTheme:
                s.appTheme === "custom" ||
                PRESETS.some((p) => p.id === s.appTheme)
                    ? s.appTheme
                    : "graphite",
            customTheme: JSON.stringify(parseCustomTheme(s.customTheme)),
            reduceTransparency: s.reduceTransparency === true,
            windowControls: s.windowControls === "windows" ? "windows" : "mac",
        };
    } catch {
        return defaults;
    }
}
export const ipc = {
    windowMaterial: async () => "none",
    settingsSet: async (key: string, value: string) => {
        const s = readSettings();
        const next = {
            ...s,
            [key]: key === "reduceTransparency" ? value === "true" : value,
        };
        localStorage.setItem("controlify.appearance", JSON.stringify(next));
        if (key === "windowControls")
            command("windowStyle", { native: value === "windows" });
        return readSettings();
    },
};
