// File: src/UI/src/components/money-view/moneyView.tsx
// Purpose: Hooks vanilla toolbar/tooltip exports to inject City Watchdog Money View UI.

import { useValue } from "cs2/api";
import type { ModuleRegistryExtend } from "cs2/modding";
import { cloneElement, forwardRef, isValidElement, type ReactElement, type ReactNode } from "react";
import { disableAllTooltips$, moneyView$ } from "../../bindings/bindings";
import { VanillaComponentResolver } from "../../utils/vanilla";
import { CwdErrorBoundary, warnOnce } from "../shared/safety";
import { MoneyViewTooltipContent } from "./moneyViewTooltip";
import { PopulationViewTooltipContent } from "./populationViewTooltip";
import { ToolbarMoneyDelta, ToolbarPopulationDelta } from "./toolbarTrendAmount";
import { MONEY_ICON, POPULATION_ICON } from "./moneyViewShared";

const LOC_MODULE = "game-ui/common/localization/loc.generated.ts";

export const StatFieldMoneyViewExtension: ModuleRegistryExtend = (Component: any) => {
    // The result is called directly so the trend can be appended. That only works for a plain
    // function; leave a memo/class replacement from another mod untouched.
    if (typeof Component !== "function" || Component.prototype?.isReactComponent) {
        warnOnce("toolbar trend (StatFieldTrend is not a function component)");
        return Component;
    }

    return (props: any) => {
        const result = Component(props);
        const moneyViewText = getMoneyViewText(props);

        if (!moneyViewText || !isValidElement(result)) {
            return result;
        }

        // Keep the vanilla stat field intact, then append the CWD trend value beside it.
        return appendMoneyViewText(result, moneyViewText);
    };
};

// Only the two toolbar tooltips are enhanced; every other DescriptionTooltip passes through.
// Info-button suppression needs nothing here: DescriptionTooltip renders the gated Tooltip.
export const DescriptionTooltipMoneyViewExtension: ModuleRegistryExtend = (Component: any) => {
    return (props: any) => {
        const kind = getToolbarTooltipKind(props);
        return kind
            ? <ToolbarTooltip Component={Component} originalProps={props} kind={kind} />
            : <Component {...props} />;
    };
};

type ToolbarTooltipKind = "money" | "population";

// Match the vanilla title component, not an icon that other tooltips may also use.
const getToolbarTooltipKind = (props: any): ToolbarTooltipKind | null => {
    const titleType = props?.title?.type;
    if (!titleType) {
        return null;
    }

    const main = VanillaComponentResolver.instance.tryGet<any>(LOC_MODULE, "Loc")?.Main;
    if (!main?.TOOLTIP_TITLE_MONEY || !main?.TOOLTIP_TITLE_POPULATION) {
        warnOnce("toolbar tooltips (vanilla titles not found)");
        return null;
    }

    if (titleType === main.TOOLTIP_TITLE_MONEY) {
        return "money";
    }

    return titleType === main.TOOLTIP_TITLE_POPULATION ? "population" : null;
};

// Money View is controlled only by the Options UI. When off, vanilla props are untouched.
const ToolbarTooltip = ({
    Component,
    originalProps,
    kind,
}: {
    Component: any;
    originalProps: any;
    kind: ToolbarTooltipKind;
}) => {
    if (!useValue(moneyView$)) {
        return <Component {...originalProps} />;
    }

    const Content = kind === "money" ? MoneyViewTooltipContent : PopulationViewTooltipContent;
    return (
        <Component
            {...originalProps}
            title={null}
            description={null}
            content={
                <CwdErrorBoundary feature={`${kind} tooltip`} fallback={originalProps.content}>
                    <Content baseContent={originalProps.content} />
                </CwdErrorBoundary>
            }
        />
    );
};

// Info button: mute vanilla game tooltips. CWD's own tooltips pass `cwdBypass` and are
// controlled by the title-bar icon (disableCwdTooltips$) inside CwdTooltip instead.
// Vanilla Tooltip is a forwardRef component, so the ref must be passed through.
export const TooltipGateExtension: ModuleRegistryExtend = (Component: any) => {
    return forwardRef((props: any, ref) => {
        const allTooltipsDisabled = useValue(disableAllTooltips$);
        const suppress = allTooltipsDisabled && props.cwdBypass !== true;
        return <Component {...props} ref={ref} disabled={suppress ? true : props.disabled} />;
    }) as any;
};

const getMoneyViewText = (props: any): ReactNode | null => {
    if (props?.unlimited === true) {
        return null;
    }

    // Vanilla icon props identify which stat field is being extended.
    if (props?.icon === MONEY_ICON) {
        return <CwdErrorBoundary feature="money trend"><ToolbarMoneyDelta /></CwdErrorBoundary>;
    }

    if (props?.icon === POPULATION_ICON) {
        return <CwdErrorBoundary feature="population trend"><ToolbarPopulationDelta /></CwdErrorBoundary>;
    }

    return null;
};

const appendMoneyViewText = (element: ReactElement<any>, moneyViewText: ReactNode): ReactElement<any> => {
    return cloneElement(
        element,
        undefined,
        <>
            {element.props.children}
            {moneyViewText}
        </>
    );
};
