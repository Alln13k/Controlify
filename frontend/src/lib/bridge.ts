import type { NativeState } from "./types";
declare global {
    interface Window {
        chrome?: { webview?: { postMessage: (data: unknown) => void } };
        ControlifyNative?: { postMessage: (json: string) => void };
        controlifyReceive?: (state: NativeState) => void;
    }
}
export const initialState: NativeState = {
    platform: "browser",
    connected: false,
    name: "Controlify",
    status: "En attente du moteur natif",
    version: "1.1.0",
    cpu: null,
    used: null,
    total: null,
};
let latest = initialState;
export function nativeState() {
    return latest;
}
window.controlifyReceive = (state) => {
    latest = state;
    window.dispatchEvent(
        new CustomEvent("controlify-state", { detail: state }),
    );
};
export function command(action: string, payload: unknown = {}) {
    const data = { action, payload };
    if (window.chrome?.webview) window.chrome.webview.postMessage(data);
    else if (window.ControlifyNative)
        window.ControlifyNative.postMessage(JSON.stringify(data));
    else
        window.dispatchEvent(
            new CustomEvent("controlify-notice", {
                detail: "Ce contrôle nécessite l’application native.",
            }),
        );
}
