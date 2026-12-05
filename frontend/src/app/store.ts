export const toast = {
    error: (error: unknown) =>
        window.dispatchEvent(
            new CustomEvent("controlify-notice", {
                detail:
                    error instanceof Error
                        ? error.message
                        : "Impossible d’enregistrer ce réglage.",
            }),
        ),
};
