// File: src/UI/src/components/shared/safety.tsx
// Purpose: Contain failures in City Watchdog's own UI so they cannot blank the shared game UI.

import { Component, type ReactNode } from "react";
import mod from "../../../mod.json";

const reported = new Set<string>();

export const warnOnce = (feature: string, error?: unknown): void => {
    if (reported.has(feature)) {
        return;
    }

    reported.add(feature);
    console.error(`${mod.id} - ${feature} unavailable`, error ?? "");
};

interface BoundaryProps {
    readonly feature: string;
    readonly onError?: () => void;
    readonly children?: ReactNode;
}

// Wrap only CWD-owned content: a boundary around vanilla nodes would hide their errors.
export class CwdErrorBoundary extends Component<BoundaryProps, { failed: boolean }> {
    state = { failed: false };

    static getDerivedStateFromError() {
        return { failed: true };
    }

    componentDidCatch(error: unknown) {
        warnOnce(this.props.feature, error);
        this.props.onError?.();
    }

    render() {
        return this.state.failed ? null : this.props.children;
    }
}
