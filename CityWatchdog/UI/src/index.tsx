// File: src/UI/src/index.tsx
// Purpose: Registers City Watchdog UI modules and vanilla UI extensions.

import { ModRegistrar, type ModuleRegistry, type ModuleRegistryExtend } from "cs2/modding";
import type { ComponentType } from "react";
import mod from "../mod.json";
import { EntryButton } from "./components/entry-button/entryButton";
import { MiniHud } from "./components/mini-hud/miniHud";
import { NotificationPanel } from "./components/panel/notification-panel/notificationPanel";
import { EditorQuickControls } from "./components/editor-quick-controls/editorQuickControls";
import { DescriptionTooltipMoneyViewExtension, StatFieldMoneyViewExtension, TooltipGateExtension } from "./components/money-view/moneyView";
import { CwdErrorBoundary, warnOnce } from "./components/shared/safety";
import { VanillaComponentResolver } from "./utils/vanilla";
// Side-effect import — webpack emits this SVG to coui://ui-mods/images/ so the C# Options UI
// Settings can reference it by raw path string (no TS importer for it on the C# side).
import "../images/NotificationIcon_PawRainbow.svg";

const STAT_FIELD_MODULE = "game-ui/game/components/toolbar/components/stat-field/stat-field.tsx";
// Vanilla export name. Keep this value aligned with the game module export.
const STAT_FIELD_VANILLA_TREND_EXPORT = "StatFieldTrend";
const TOOLTIP_MODULE = "game-ui/common/tooltip/tooltip.tsx";
const TOOLTIP_EXPORT = "Tooltip";
const DESCRIPTION_TOOLTIP_MODULE = "game-ui/common/tooltip/description-tooltip/description-tooltip.tsx";
const DESCRIPTION_TOOLTIP_EXPORT = "DescriptionTooltip";

// The game runs every mod's registrar in one loop with no try/catch: a throw here would also
// stop every mod registered after CWD. Each step is isolated.
const safely = (feature: string, step: () => void) => {
    try {
        step();
    } catch (error) {
        warnOnce(feature, error);
    }
};

const extendSafe = (
    registry: ModuleRegistry,
    modulePath: string,
    exportId: string,
    extension: ModuleRegistryExtend
) => {
    safely(`extension ${exportId}`, () => {
        // extend() silently creates a missing export, so check first.
        if (!registry.registry.get(modulePath)?.[exportId]) {
            throw new Error(`${modulePath}#${exportId} was not found`);
        }

        registry.extend(modulePath, exportId, extension);
    });
};

const appendSafe = (registry: ModuleRegistry, target: "Game" | "Editor" | "GameTopLeft", feature: string, Content: ComponentType) => {
    safely(feature, () => {
        registry.append(target, () => (
            <CwdErrorBoundary feature={feature}>
                <Content />
            </CwdErrorBoundary>
        ));
    });
};

const register: ModRegistrar = (moduleRegistry) => {
    safely("vanilla resolver", () => VanillaComponentResolver.setRegistry(moduleRegistry));
    extendSafe(moduleRegistry, STAT_FIELD_MODULE, STAT_FIELD_VANILLA_TREND_EXPORT, StatFieldMoneyViewExtension);
    extendSafe(moduleRegistry, TOOLTIP_MODULE, TOOLTIP_EXPORT, TooltipGateExtension);
    extendSafe(moduleRegistry, DESCRIPTION_TOOLTIP_MODULE, DESCRIPTION_TOOLTIP_EXPORT, DescriptionTooltipMoneyViewExtension);
    appendSafe(moduleRegistry, "GameTopLeft", "entry button", EntryButton);
    appendSafe(moduleRegistry, "Game", "notification panel", NotificationPanel);
    appendSafe(moduleRegistry, "Game", "mini HUD", MiniHud);
    appendSafe(moduleRegistry, "Editor", "editor quick controls", EditorQuickControls);
};

export default register;
