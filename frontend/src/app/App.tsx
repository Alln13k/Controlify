// Worket's shell/sidebar/page composition, connected to the existing native Controlify engines.
import { useEffect, useState } from "react";
import {
    Home,
    Volume2,
    Grid2X2,
    Activity,
    Music2,
    Bot,
    Brush,
    Settings,
    Search,
    Plus,
    Monitor,
    Mic,
    ShieldCheck,
} from "lucide-react";
import { Button } from "@/components/Button";
import {
    ThemeGallery,
    CustomThemeEditor,
    WindowControlsSetting,
} from "@/features/settings/ThemeSettings";
import { useAppearance } from "./useAppearance";
import { useSettings, qk } from "@/lib/queries";
import { ipc, readSettings } from "@/lib/ipc";
import { useQueryClient } from "@tanstack/react-query";
import { command, initialState, nativeState } from "@/lib/bridge";
import type { NativeState, Channel } from "@/lib/types";
import { WindowControls } from "./WindowControls";
import { FreeBoard } from "@/components/FreeBoard";

const pages = [
    ["Accueil", Home],
    ["Audio", Volume2],
    ["Stream Deck", Grid2X2],
    ["Monitoring", Activity],
    ["Média", Music2],
    ["AI Monitor", Bot],
    ["Nettoyage", Brush],
    ["Réglages", Settings],
] as const;
function gib(n: number) {
    return (
        (n / 1073741824).toLocaleString("fr-FR", { maximumFractionDigits: 1 }) +
        " Go"
    );
}
function Panel({
    title,
    children,
}: {
    title: string;
    children: React.ReactNode;
}) {
    return (
        <section className="panel glass">
            <h2>{title}</h2>
            <div className="section-body">{children}</div>
        </section>
    );
}
export function App() {
    useAppearance();
    const { data: settings } = useSettings();
    const [state, setState] = useState<NativeState>(nativeState);
    const [page, setPage] = useState("Accueil");
    const [search, setSearch] = useState("");
    const [notice, setNotice] = useState("");
    const [history, setHistory] = useState<(number | null)[]>([]);
    useEffect(() => {
        const receive = (e: Event) => {
            const s = (e as CustomEvent<NativeState>).detail;
            setState(s);
            setHistory((old) =>
                s.connected ? [...old, s.cpu].slice(-60) : [],
            );
        };
        const error = (e: Event) =>
            setNotice(String((e as CustomEvent).detail));
        window.addEventListener("controlify-state", receive);
        window.addEventListener("controlify-notice", error);
        command("ready", {
            nativeControls: readSettings().windowControls === "windows",
        });
        return () => {
            window.removeEventListener("controlify-state", receive);
            window.removeEventListener("controlify-notice", error);
        };
    }, []);
    useEffect(() => {
        if (!notice) return;
        const id = setTimeout(() => setNotice(""), 7000);
        return () => clearTimeout(id);
    }, [notice]);
    const desktop = state.platform === "windows";
    return (
        <>
            <div className="horizon" />
            <div className="shell" data-platform={state.platform}>
                <aside className="sidebar glass glass--thin">
                    {desktop && settings?.windowControls !== "windows" && (
                        <div
                            className="titlebar"
                            onMouseDown={(e) => {
                                if (e.target === e.currentTarget)
                                    command("drag");
                            }}
                        >
                            <WindowControls />
                        </div>
                    )}
                    <div
                        className="brand"
                        onMouseDown={() => desktop && command("drag")}
                    >
                        <Monitor size={26} />
                        Controlify
                    </div>
                    <label className="search-trigger">
                        <Search />
                        <input
                            aria-label="Rechercher une page"
                            placeholder="Rechercher"
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </label>
                    <nav className="nav" aria-label="Navigation principale">
                        {pages
                            .filter(
                                ([name]) =>
                                    (!desktop || name === "Accueil") &&
                                    name !== "Réglages" &&
                                    name
                                        .toLowerCase()
                                        .includes(search.toLowerCase()),
                            )
                            .map(([name, Icon]) => (
                                <a
                                    href={"#" + name}
                                    key={name}
                                    className={page === name ? "active" : ""}
                                    onClick={(e) => {
                                        e.preventDefault();
                                        setPage(name);
                                    }}
                                >
                                    <Icon />
                                    {name}
                                </a>
                            ))}
                    </nav>
                    <div className="sidebar__group">
                        <div className="sidebar__label">Connexion locale</div>
                        <div className="nav-project">
                            <span className="live-dot" />
                            <span className="truncate">
                                {state.connected ? state.name : state.status}
                            </span>
                        </div>
                        <p className="faint connection-note">
                            {desktop
                                ? "Agent Windows actif"
                                : state.connected
                                  ? "Identité du PC vérifiée"
                                  : "Associez votre tablette à un PC."}
                        </p>
                    </div>
                    <div className="sidebar__foot">
                        <Button
                            variant="primary"
                            icon={<Plus />}
                            onClick={() =>
                                desktop ? command("pair") : setPage("Connexion")
                            }
                        >
                            {desktop
                                ? "Associer une tablette"
                                : "Connecter un PC"}
                        </Button>
                        <nav className="nav">
                            <a
                                href="#settings"
                                className={page === "Réglages" ? "active" : ""}
                                onClick={(e) => {
                                    e.preventDefault();
                                    setPage("Réglages");
                                }}
                            >
                                <Settings />
                                Réglages
                            </a>
                        </nav>
                    </div>
                </aside>
                <main className="stage glass glass--thin">
                    <div
                        className="stage__drag"
                        onMouseDown={() => desktop && command("drag")}
                    />
                    <div className="stage__scroll">
                        <div className="page">
                            <header className="page-head">
                                <div>
                                    <h1>
                                        {page === "Accueil"
                                            ? "Votre centre de contrôle"
                                            : page}
                                    </h1>
                                    <p>
                                        {page === "Accueil"
                                            ? state.name
                                            : "Controlify · " + state.status}
                                    </p>
                                </div>
                                <span className="connection-chip">
                                    <ShieldCheck size={15} />
                                    {state.connected
                                        ? "Connexion sécurisée"
                                        : "Local · sans compte"}
                                </span>
                            </header>
                            {state.error && (
                                <p role="alert" className="error-banner">
                                    {state.error}
                                </p>
                            )}
                            {desktop && page !== "Réglages" ? (
                                <Panel title="Agent Windows">
                                    <p>Controlify est actif. Utilisez votre tablette pour le mixeur audio, le monitoring et les raccourcis.</p>
                                    <Button onClick={() => command("pair")}>Associer une tablette</Button>
                                    <Button onClick={() => command("devices")}>Gérer les appareils autorisés</Button>
                                    <p className="faint">Fermer cette fenêtre laisse le service disponible dans la zone de notification.</p>
                                </Panel>
                            ) : page === "Réglages" ? (
                                <SettingsPage state={state} />
                            ) : page === "Connexion" ||
                              (!state.connected && !desktop) ? (
                                <Pairing state={state} />
                            ) : page === "Audio" ? (
                                <Audio audio={state.audio} />
                            ) : page === "Accueil" || page === "Monitoring" ? (
                                <>
                                    <HomeBoard
                                        state={state}
                                        history={history}
                                        monitoring={page === "Monitoring"}
                                    />
                                    {page === "Monitoring" && (
                                        <Resources data={state.resources} />
                                    )}
                                </>
                            ) : (
                                <Panel title="Module indisponible">
                                    <p>
                                        Ce module n’est pas encore implémenté
                                        dans cette version.
                                    </p>
                                    <p className="faint">
                                        Aucune donnée de démonstration n’est
                                        présentée.
                                    </p>
                                    <Button onClick={() => setPage("Accueil")}>
                                        Revenir à l’accueil
                                    </Button>
                                </Panel>
                            )}
                        </div>
                    </div>
                </main>
            </div>
            {notice && (
                <div className="controlify-toast glass" role="alert">
                    {notice}
                    <button onClick={() => setNotice("")} aria-label="Fermer">
                        ×
                    </button>
                </div>
            )}
        </>
    );
}
function Chart({ values }: { values: (number | null)[] }) {
    return (
        <div>
            <svg
                className="cpu-chart"
                viewBox="0 0 600 100"
                preserveAspectRatio="none"
                role="img"
                aria-label="Historique réel du processeur, 0 à 100 pour cent"
            >
                {[0, 25, 50, 75, 100].map((y) => (
                    <line
                        key={y}
                        x1={0}
                        x2={600}
                        y1={y}
                        y2={y}
                        stroke="var(--line)"
                    />
                ))}
                {values
                    .slice(1)
                    .map((b, i) =>
                        values[i] != null && b != null ? (
                            <line
                                key={i}
                                x1={(i / 59) * 600}
                                x2={((i + 1) / 59) * 600}
                                y1={100 - values[i]!}
                                y2={100 - b}
                                stroke="var(--ember)"
                                strokeWidth={2}
                            />
                        ) : null,
                    )}
            </svg>
            <small className="faint">60 dernières mesures · 0–100 %</small>
        </div>
    );
}
function Fader({
    channel,
    target,
    title,
}: {
    channel: Channel;
    target: string;
    title?: string;
}) {
    const [volume, setVolume] = useState(channel.volume);
    const [editing, setEditing] = useState(false);
    const [pending, setPending] = useState(false);
    useEffect(() => {
        if (!editing && !pending) setVolume(channel.volume);
    }, [channel.volume, editing, pending]);
    useEffect(() => {
        if (!pending) return;
        const t = setTimeout(() => setPending(false), 1200);
        return () => clearTimeout(t);
    }, [pending]);
    const commit = () => {
        setEditing(false);
        setPending(true);
        command("audio", { target, sessionId: channel.id, volume });
    };
    return (
        <div className="audio-fader audio-fader--vertical">
            <div className="audio-fader__head">
                <strong>{title || channel.name}</strong>
                <span className="muted">{Math.round(volume * 100)} %</span>
            </div>
            <input
                type="range"
                aria-orientation="vertical"
                min={0}
                max={1}
                step={0.01}
                aria-label={"Volume " + (title || channel.name)}
                value={volume}
                onChange={(e) => {
                    setEditing(true);
                    setVolume(Number(e.target.value));
                }}
                onPointerUp={commit}
                onKeyUp={(e) => {
                    if (
                        [
                            "ArrowLeft",
                            "ArrowRight",
                            "ArrowUp",
                            "ArrowDown",
                            "Home",
                            "End",
                        ].includes(e.key)
                    )
                        commit();
                }}
                onBlur={() => {
                    if (editing) commit();
                }}
            />
            <Button
                size="sm"
                variant={channel.mute ? "primary" : "ghost"}
                onClick={() =>
                    command("audio", {
                        target,
                        sessionId: channel.id,
                        mute: !channel.mute,
                    })
                }
            >
                {channel.mute ? "Réactiver le son" : "Couper le son"}
            </Button>
        </div>
    );
}
function Audio({ audio }: { audio: NativeState["audio"] }) {
    const channels = [
        ...(audio?.master
            ? [
                  {
                      id: "master",
                      title: "Sortie principale",
                      target: "master",
                      channel: audio.master,
                  },
              ]
            : []),
        ...(audio?.microphone
            ? [
                  {
                      id: "microphone",
                      title: "Microphone",
                      target: "microphone",
                      channel: audio.microphone,
                  },
              ]
            : []),
        ...(audio?.sessions.map((channel) => ({
            id: "session-" + channel.id,
            title: channel.name,
            target: "session",
            channel,
        })) || []),
    ];
    return channels.length ? (
        <FreeBoard
            name="audio"
            widgets={channels.map((c) => ({
                id: c.id,
                title: c.title,
                content: (
                    <Panel title={c.title}>
                        <Fader channel={c.channel} target={c.target} />
                    </Panel>
                ),
            }))}
        />
    ) : (
        <Panel title="Audio">
            <p className="faint">Aucun périphérique ou session disponible.</p>
        </Panel>
    );
}
function HomeBoard({
    state,
    history,
    monitoring,
}: {
    state: NativeState;
    history: (number | null)[];
    monitoring: boolean;
}) {
    const widgets = [
        {
            id: "cpu",
            title: "Processeur",
            content: (
                <Panel title="Processeur">
                    <div className="big-value">
                        {state.cpu == null
                            ? "—"
                            : state.cpu.toLocaleString("fr-FR", {
                                  maximumFractionDigits: 1,
                              })}
                        <small>
                            {state.cpu == null ? "Indisponible" : "%"}
                        </small>
                    </div>
                    <Chart values={history} />
                </Panel>
            ),
        },
        {
            id: "memory",
            title: "Mémoire",
            content: (
                <Panel title="Mémoire">
                    <div
                        className="memory-meter"
                        style={
                            {
                                "--value":
                                    state.used != null && state.total
                                        ? (state.used / state.total) * 100 + "%"
                                        : "0%",
                            } as React.CSSProperties
                        }
                    >
                        <span>
                            {state.used != null && state.total
                                ? Math.round((state.used / state.total) * 100) +
                                  "%"
                                : "—"}
                        </span>
                    </div>
                    <p className="muted">
                        {state.used != null && state.total
                            ? gib(state.used) + " / " + gib(state.total)
                            : "Indisponible"}
                    </p>
                </Panel>
            ),
        },
    ];
    if (!monitoring) {
        if (state.audio?.master)
            widgets.push({
                id: "volume",
                title: "Volume général",
                content: (
                    <Panel title="Volume général">
                        <Fader channel={state.audio.master} target="master" />
                    </Panel>
                ),
            });
        widgets.push({
            id: "pc",
            title: "Votre PC",
            content: (
                <Panel title="Votre PC">
                    <p>{state.os || "Système indisponible"}</p>
                    <p className="faint">
                        GPU, températures et FPS : indisponibles.
                    </p>
                    {state.audio?.microphone && (
                        <Button
                            icon={<Mic />}
                            onClick={() =>
                                command("audio", {
                                    target: "microphone",
                                    mute: !state.audio!.microphone!.mute,
                                })
                            }
                        >
                            {state.audio.microphone.mute
                                ? "Réactiver le micro"
                                : "Couper le micro"}
                        </Button>
                    )}
                    {state.platform === "windows" && (
                        <Button onClick={() => command("devices")}>
                            Appareils autorisés
                        </Button>
                    )}
                </Panel>
            ),
        });
    }
    return (
        <FreeBoard
            key={monitoring ? "monitoring" : "home"}
            name={monitoring ? "monitoring" : "home"}
            widgets={widgets}
        />
    );
}
function Resources({ data }: { data: NativeState["resources"] }) {
    return (
        <div className="overview">
            <Panel title="Stockage">
                {data?.drives.map((d) => (
                    <div className="resource-row" key={d.name}>
                        <strong>{d.name}</strong>
                        <span className="muted">
                            {gib(d.availableBytes)} libres / {gib(d.totalBytes)}
                        </span>
                        <progress
                            max={d.totalBytes}
                            value={d.totalBytes - d.availableBytes}
                        />
                    </div>
                ))}
                {!data && <p className="faint">En attente des données.</p>}
            </Panel>
            <Panel title="Processus · mémoire résidente">
                {data?.processes.map((p) => (
                    <div className="process-row" key={p.id}>
                        <span>
                            {p.name}
                            <small className="faint"> · {p.id}</small>
                        </span>
                        <span className="mono muted">
                            {Math.round(p.workingSetBytes / 1048576)} Mo
                        </span>
                    </div>
                ))}
                {!data && <p className="faint">Indisponible</p>}
            </Panel>
        </div>
    );
}
function SettingsPage({ state }: { state: NativeState }) {
    const { data: s } = useSettings();
    const qc = useQueryClient();
    if (!s) return null;
    const set = async (k: string, v: string) => {
        try {
            qc.setQueryData(qk.settings, await ipc.settingsSet(k, v));
        } catch (e) {
            window.dispatchEvent(
                new CustomEvent("controlify-notice", { detail: String(e) }),
            );
        }
    };
    return (
        <>
            <Panel title="Apparence">
                <p className="muted">
                    Chaque thème existe en clair et en sombre.
                </p>
                <ThemeGallery />
                {s.appTheme === "custom" && <CustomThemeEditor />}
                <div className="setting-row">
                    <span>Mode</span>
                    <div
                        className="segmented"
                        role="radiogroup"
                        aria-label="Mode"
                    >
                        {(["system", "light", "dark"] as const).map(
                            (mode, i) => (
                                <button
                                    role="radio"
                                    aria-checked={s.theme === mode}
                                    className={s.theme === mode ? "on" : ""}
                                    key={mode}
                                    onClick={() => set("theme", mode)}
                                >
                                    {["Système", "Clair", "Sombre"][i]}
                                </button>
                            ),
                        )}
                    </div>
                </div>
                <label className="setting-row">
                    <span>
                        Réduire la transparence
                        <small className="faint">
                            Surfaces opaques pour plus de contraste.
                        </small>
                    </span>
                    <input
                        type="checkbox"
                        className="switch"
                        checked={s.reduceTransparency}
                        onChange={(e) =>
                            set("reduceTransparency", String(e.target.checked))
                        }
                    />
                </label>
                {state.platform === "windows" && <WindowControlsSetting />}
            </Panel>
            <Panel title="Connexion">
                <p>
                    Controlify {state.version} · {state.status}
                </p>
                {state.platform === "windows" ? (
                    <div className="row-actions">
                        <Button onClick={() => command("pair")}>
                            Associer une tablette
                        </Button>
                        <Button onClick={() => command("devices")}>
                            Appareils autorisés
                        </Button>
                        <Button
                            variant="danger"
                            onClick={() => {
                                if (confirm("Arrêter le serveur Controlify ?"))
                                    command("quit");
                            }}
                        >
                            Quitter l’agent
                        </Button>
                    </div>
                ) : (
                    <Button
                        variant="danger"
                        onClick={() => {
                            if (
                                confirm(
                                    "Dissocier cette tablette ? Vous devrez l’associer à nouveau.",
                                )
                            )
                                command("forget");
                        }}
                    >
                        Dissocier cette tablette
                    </Button>
                )}
            </Panel>
        </>
    );
}
function Pairing({ state }: { state: NativeState }) {
    const [uri, setUri] = useState("");
    const [id, setId] = useState("");
    const [code, setCode] = useState("");
    const [verified, setVerified] = useState(false);
    const selected = state.computers?.find((p) => p.agentId === id);
    return (
        <>
            <Panel title="Associer votre PC">
                <p className="muted">
                    Ouvrez l’association sur le PC, puis scannez son QR code.
                </p>
                <Button variant="primary" onClick={() => command("scan")}>
                    Scanner le QR code
                </Button>
                <label className="field">
                    Lien complet d’association
                    <input
                        className="input"
                        value={uri}
                        onChange={(e) => setUri(e.target.value)}
                        placeholder="controlify://pair…"
                    />
                </label>
                <Button
                    disabled={!uri}
                    onClick={() => command("pairUri", { uri })}
                >
                    Associer avec le lien
                </Button>
            </Panel>
            <Panel title="Code manuel">
                <Button onClick={() => command("discover")}>
                    Rechercher les PC
                </Button>
                <div className="row-actions">
                    {state.computers?.map((p) => (
                        <Button
                            key={p.agentId}
                            onClick={() => {
                                setId(p.agentId);
                                setVerified(false);
                            }}
                        >
                            {p.name}
                        </Button>
                    ))}
                </div>
                {selected && (
                    <>
                        <p>
                            Empreinte :{" "}
                            <strong className="mono">
                                {selected.fingerprint
                                    .slice(0, 12)
                                    .toUpperCase()
                                    .match(/.{4}/g)
                                    ?.join("-")}
                            </strong>
                        </p>
                        <label className="setting-row">
                            <span>
                                Elle correspond à celle affichée sur mon PC
                            </span>
                            <input
                                type="checkbox"
                                checked={verified}
                                onChange={(e) => setVerified(e.target.checked)}
                            />
                        </label>
                        <input
                            className="input"
                            aria-label="Code à six chiffres"
                            inputMode="numeric"
                            value={code}
                            onChange={(e) =>
                                setCode(e.target.value.slice(0, 8))
                            }
                        />
                        <Button
                            disabled={!verified}
                            onClick={() => command("pairManual", { id, code })}
                        >
                            Associer avec le code
                        </Button>
                    </>
                )}
            </Panel>
        </>
    );
}
