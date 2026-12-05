import { useQuery } from "@tanstack/react-query";
import { readSettings } from "./ipc";
export const qk = { settings: ["settings"] };
export function useSettings() {
    return useQuery({
        queryKey: qk.settings,
        queryFn: async () => readSettings(),
        staleTime: Infinity,
    });
}
