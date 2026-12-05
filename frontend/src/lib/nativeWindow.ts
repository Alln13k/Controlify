import { command, nativeState } from "./bridge";
export function getCurrentWindow() {
    return {
        close: async () => command("close"),
        minimize: async () => command("minimize"),
        isFullscreen: async () => nativeState().fullscreen ?? false,
        setFullscreen: async (value: boolean) => command("maximize", { value }),
        setDecorations: async (value: boolean) =>
            command("windowStyle", { native: value }),
        onFocusChanged: async (
            callback: (event: { payload: boolean }) => void,
        ) => {
            const fn = () =>
                callback({ payload: nativeState().focused ?? true });
            window.addEventListener("controlify-state", fn);
            return () => window.removeEventListener("controlify-state", fn);
        },
        onResized: async (callback: () => void) => {
            window.addEventListener("resize", callback);
            return () => window.removeEventListener("resize", callback);
        },
    };
}
