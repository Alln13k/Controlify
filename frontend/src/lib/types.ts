export interface Settings {
    theme: "system" | "light" | "dark";
    appTheme: import("./themes").ThemeId;
    customTheme: string;
    reduceTransparency: boolean;
    windowControls: "mac" | "windows";
}
export interface AppError {
    message?: string;
}
export interface Channel {
    id?: string;
    name: string;
    volume: number;
    mute: boolean;
}
export interface NativeState {
    platform: "windows" | "android" | "browser";
    connected: boolean;
    name: string;
    status: string;
    version: string;
    cpu: number | null;
    used: number | null;
    total: number | null;
    audio?: {
        master: Channel | null;
        microphone: Channel | null;
        sessions: Channel[];
    };
    resources?: {
        drives: { name: string; totalBytes: number; availableBytes: number }[];
        processes: { id: number; name: string; workingSetBytes: number }[];
    };
    os?: string;
    error?: string;
    computers?: {
        agentId: string;
        name: string;
        hosts: string[];
        port: number;
        fingerprint: string;
    }[];
    fullscreen?: boolean;
    focused?: boolean;
}
