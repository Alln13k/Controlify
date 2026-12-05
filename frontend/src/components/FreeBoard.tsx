import {
    useEffect,
    useRef,
    useState,
    type ReactNode,
    type PointerEvent,
} from "react";
import { GripHorizontal, MoveDownRight, RotateCcw } from "lucide-react";
import { Button } from "./Button";
import { fitPlacement, parseLayout, type Placement } from "@/lib/layout";

export function FreeBoard({
    name,
    widgets,
}: {
    name: string;
    widgets: { id: string; title: string; content: ReactNode }[];
}) {
    const storage = "controlify.layout." + name;
    const [layout, setLayout] = useState(() =>
        parseLayout(localStorage.getItem(storage)),
    );
    const [editing, setEditing] = useState(false);
    const [width, setWidth] = useState(0);
    const [warning, setWarning] = useState("");
    const ref = useRef<HTMLDivElement>(null);
    const active = useRef<{
        id: string;
        kind: "move" | "resize";
        px: number;
        py: number;
        initial: Placement;
    } | null>(null);
    useEffect(() => {
        if (typeof ResizeObserver === "undefined") {
            const measure = () => setWidth(ref.current?.clientWidth || 0);
            measure();
            window.addEventListener("resize", measure);
            return () => window.removeEventListener("resize", measure);
        }
        const observer = new ResizeObserver(([entry]) =>
            setWidth(entry.contentRect.width),
        );
        if (ref.current) observer.observe(ref.current);
        return () => observer.disconnect();
    }, []);
    useEffect(() => {
        const timer = setTimeout(() => {
            try {
                localStorage.setItem(storage, JSON.stringify(layout));
            } catch {
                setWarning("La disposition ne peut pas être enregistrée.");
            }
        }, 300);
        return () => clearTimeout(timer);
    }, [layout, storage]);
    const columns = Math.max(1, Math.floor(width / 240));
    const cell = Math.max(180, (width - (columns - 1) * 16) / columns);
    const placements = widgets.map((widget, index) =>
        fitPlacement(
            layout[widget.id] || {
                x: (index % columns) * (cell + 16),
                y: Math.floor(index / columns) * 390,
                w: cell,
                h: 374,
            },
            width || 240,
        ),
    );
    const start = (
        event: PointerEvent<HTMLButtonElement>,
        id: string,
        kind: "move" | "resize",
        initial: Placement,
    ) => {
        if (!editing) return;
        event.preventDefault();
        event.currentTarget.setPointerCapture(event.pointerId);
        active.current = {
            id,
            kind,
            px: event.clientX,
            py: event.clientY,
            initial,
        };
    };
    const move = (event: PointerEvent<HTMLButtonElement>) => {
        const drag = active.current;
        if (!drag) return;
        const dx = event.clientX - drag.px,
            dy = event.clientY - drag.py;
        const next = fitPlacement(
            drag.kind === "move"
                ? {
                      ...drag.initial,
                      x: drag.initial.x + dx,
                      y: drag.initial.y + dy,
                  }
                : {
                      ...drag.initial,
                      w: drag.initial.w + dx,
                      h: drag.initial.h + dy,
                  },
            width,
        );
        setLayout((old) => ({ ...old, [drag.id]: next }));
    };
    const stop = () => {
        active.current = null;
    };
    return (
        <>
            <div className="dash-toolbar">
                <span className="faint">
                    {editing
                        ? "Déplacez les modules par leur poignée. Redimensionnez par le coin."
                        : "Disposition enregistrée sur cet appareil."}
                </span>
                <Button
                    size="sm"
                    onClick={() => setEditing(!editing)}
                    aria-pressed={editing}
                >
                    {editing ? "Terminer" : "Organiser"}
                </Button>
                {editing && (
                    <Button
                        size="sm"
                        icon={<RotateCcw />}
                        onClick={() => {
                            if (
                                confirm(
                                    "Réinitialiser la disposition de cette page ?",
                                )
                            )
                                setLayout({});
                        }}
                    >
                        Réinitialiser
                    </Button>
                )}
            </div>
            {warning && <p role="alert">{warning}</p>}
            <div
                className={
                    "free-board " + (editing ? "free-board--editing" : "")
                }
                ref={ref}
                style={{
                    height: Math.max(
                        390,
                        ...placements.map((r) => r.y + r.h + 16),
                    ),
                }}
            >
                {widgets.map((widget, index) => {
                    const r = placements[index];
                    return (
                        <div
                            className="free-widget"
                            key={widget.id}
                            style={{
                                left: r.x,
                                top: r.y,
                                width: r.w,
                                height: r.h,
                            }}
                        >
                            {editing && (
                                <button
                                    className="widget__bar free-grip"
                                    aria-label={"Déplacer " + widget.title}
                                    onPointerDown={(e) =>
                                        start(e, widget.id, "move", r)
                                    }
                                    onPointerMove={move}
                                    onPointerUp={stop}
                                    onPointerCancel={stop}
                                    onKeyDown={(e) => {
                                        if (
                                            ![
                                                "ArrowLeft",
                                                "ArrowRight",
                                                "ArrowUp",
                                                "ArrowDown",
                                            ].includes(e.key)
                                        )
                                            return;
                                        e.preventDefault();
                                        setLayout((old) => ({
                                            ...old,
                                            [widget.id]: fitPlacement(
                                                {
                                                    ...r,
                                                    x:
                                                        r.x +
                                                        (e.key === "ArrowRight"
                                                            ? 16
                                                            : e.key ===
                                                                "ArrowLeft"
                                                              ? -16
                                                              : 0),
                                                    y:
                                                        r.y +
                                                        (e.key === "ArrowDown"
                                                            ? 16
                                                            : e.key ===
                                                                "ArrowUp"
                                                              ? -16
                                                              : 0),
                                                },
                                                width,
                                            ),
                                        }));
                                    }}
                                >
                                    <GripHorizontal />
                                    <span>{widget.title}</span>
                                </button>
                            )}
                            <div className="widget__body">{widget.content}</div>
                            {editing && (
                                <button
                                    className="free-resize"
                                    aria-label={
                                        "Redimensionner " + widget.title
                                    }
                                    onPointerDown={(e) =>
                                        start(e, widget.id, "resize", r)
                                    }
                                    onPointerMove={move}
                                    onPointerUp={stop}
                                    onPointerCancel={stop}
                                    onKeyDown={(e) => {
                                        if (
                                            ![
                                                "ArrowLeft",
                                                "ArrowRight",
                                                "ArrowUp",
                                                "ArrowDown",
                                            ].includes(e.key)
                                        )
                                            return;
                                        e.preventDefault();
                                        setLayout((old) => ({
                                            ...old,
                                            [widget.id]: fitPlacement(
                                                {
                                                    ...r,
                                                    w:
                                                        r.w +
                                                        (e.key === "ArrowRight"
                                                            ? 16
                                                            : e.key ===
                                                                "ArrowLeft"
                                                              ? -16
                                                              : 0),
                                                    h:
                                                        r.h +
                                                        (e.key === "ArrowDown"
                                                            ? 16
                                                            : e.key ===
                                                                "ArrowUp"
                                                              ? -16
                                                              : 0),
                                                },
                                                width,
                                            ),
                                        }));
                                    }}
                                >
                                    <MoveDownRight />
                                </button>
                            )}
                        </div>
                    );
                })}
            </div>
        </>
    );
}
