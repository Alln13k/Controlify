import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import "./design/tokens.css";
import "./design/base.css";
import "./design/glass.css";
import "./design/components.css";
import "./design/layout.css";
import "./design/features.css";
import "./design/chrome.css";
import "./design/dashboard.css";
import "./controlify.css";
import { App } from "./app/App";
createRoot(document.getElementById("root")!).render(
    <QueryClientProvider
        client={
            new QueryClient({ defaultOptions: { queries: { retry: false } } })
        }
    >
        <App />
    </QueryClientProvider>,
);
