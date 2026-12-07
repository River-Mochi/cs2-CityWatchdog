// File: src/UI/src/components/panel/notification-panel/notificationPanelFrame.tsx
// Purpose: CWD panel frame, title bar, drag, and shared tooltip wrapper.

import { useValue } from "cs2/api";
import { getModule } from "cs2/modding";
import { Button, FormattedParagraphs, Panel, Tooltip } from "cs2/ui";
import { useEffect, type ReactElement, type ReactNode } from "react";
import {
  disableCwdTooltips$,
  interfaceScaleEnabled$,
  mainPanelOpacity$,
  OnDisableCwdTooltipsToggle,
  OnToggleInterfaceScale,
} from "../../../bindings/bindings";
import { VanillaComponentResolver } from "../../../utils/vanilla";
import { playSelectSound } from "../../../utils/uiSound";
import ScalePanelsPath from "../../../../images/ScalePanels.svg";
import ScalePanelsOutlinePath from "../../../../images/ScalePanelsOutline.svg";
import TitleBarIconPath from "../../../../images/PawOutline01.svg";
import TitleBarHoverIconPath from "../../../../images/PawOutline01Hover.svg";
import styles from "./notificationPanel.module.scss";
import type { Localize } from "./notificationData";
import { usePanelDrag } from "./usePanelDrag";

const roundButtonHighlightStyle = getModule(
  "game-ui/common/input/button/themes/round-highlight-button.module.scss",
  "classes",
);

const modIconSrc = TitleBarIconPath;
const scalePanelsSrc = ScalePanelsPath;

const getMainPanelOpacityClass = (value: number) => {
  const normalized = Math.round(
    Math.min(100, Math.max(30, Number.isFinite(value) ? value : 80)) / 5,
  ) * 5;

  return styles[`opacity${normalized}`] ?? styles.opacity80;
};

const renderTooltipLines = (tooltip: ReactNode): ReactNode =>
  typeof tooltip === "string" && tooltip.includes("\n")
    ? <FormattedParagraphs className={styles.tooltipParagraphs}>{tooltip}</FormattedParagraphs>
    : tooltip;

// CWD tooltips stay separate from the game's global tooltip toggle.
export const CwdTooltip = ({
  tooltip,
  alwaysVisible,
  children,
}: {
  tooltip: ReactNode;
  alwaysVisible?: boolean;
  children: ReactElement;
}) => {
  const cwdTooltipsDisabled = useValue(disableCwdTooltips$);

  if (cwdTooltipsDisabled && !alwaysVisible) {
    return <>{children}</>;
  }

  return (
    <Tooltip {...{ cwdBypass: true }} tooltip={renderTooltipLines(tooltip)}>
      {children}
    </Tooltip>
  );
};

export const DraggablePanelFrame = ({
  savedOffset,
  localize,
  panelTitle,
  sortIconSrc,
  sortTooltip,
  panelCollapsed,
  allSectionsExpanded,
  layoutKey,
  onTitleClick,
  onPanelCollapsedToggle,
  onCloseClick,
  children,
}: {
  savedOffset: { x: number; y: number };
  localize: Localize;
  panelTitle: string;
  sortIconSrc: string;
  sortTooltip: string;
  panelCollapsed: boolean;
  allSectionsExpanded: boolean;
  layoutKey: string;
  onTitleClick: () => void;
  onPanelCollapsedToggle: () => void;
  onCloseClick: () => void;
  children: ReactNode;
}) => {
  const mainPanelOpacity = useValue(mainPanelOpacity$);
  const cwdTooltipsDisabled = useValue(disableCwdTooltips$);
  const interfaceScaleEnabled = useValue(interfaceScaleEnabled$);
  const mainPanelOpacityClass = getMainPanelOpacityClass(mainPanelOpacity);

  const {
    panelOffset,
    panelDragging,
    panelElementRef,
    handlePanelDragStart,
    scheduleClamp,
  } = usePanelDrag(savedOffset);

  useEffect(() => {
    scheduleClamp();
  }, [layoutKey, interfaceScaleEnabled, scheduleClamp]);

  const titleBarTooltip = cwdTooltipsDisabled
    ? localize(
      "TitleBarTooltipPanelOff",
      "City Watchdog tooltips are OFF.\nClick to turn them back on.",
    )
    : localize(
      "TitleBarTooltipPanelOn",
      "- Click the title or sort icon to cycle views.\n- Drag the title or bottom grip to move.\n- More features in Options.",
    );

  const scaleTooltip = interfaceScaleEnabled
    ? localize(
      "InterfaceScaleOn",
      "Bigger UI is ON.\nClick to return the game interface to normal size.",
    )
    : localize(
      "InterfaceScaleOff",
      "Make the whole game interface bigger — panels and text.\nAffects the entire game and stays on until you turn it off.",
    );

  const panelCollapseTooltip = localize("PanelCollapseToggle", "Expand/collapse whole panel.");
  const dragTitleTooltip = `${sortTooltip}\n${localize("DragTitleBar", "Click to cycle views. Drag to move panel.")}`;
  const dragGripTooltip = localize("DragPanelGrip", "Drag to move panel.");
  const cycleTitle = () => {
    playSelectSound();
    onTitleClick();
  };
  const scaleIcon = interfaceScaleEnabled ? scalePanelsSrc : ScalePanelsOutlinePath;

  const grip = (
    <div
      className={`${styles.dragGrip} ${panelDragging ? styles.dragGripActive : ""}`}
      onMouseDown={handlePanelDragStart}
      aria-label={dragGripTooltip}
    >
      <svg className={styles.dragGripIcon} viewBox="3 8 14 8" aria-hidden="true" focusable="false">
        <path d="M3 15V13H5V15H3 M3 11V9H5V11H3 M7 15V13H9V15H7 M7 11V9H9V11H7 M11 15V13H13V15H11 M11 11V9H13V11H11 M15 15V13H17V15H15 M15 11V9H17V11H15Z" />
      </svg>
    </div>
  );

  return (
    <div
      ref={panelElementRef}
      className={styles.panelAnchor}
      style={{ transform: `translate(${panelOffset.x}px, ${panelOffset.y}px)` }}
    >
      <Panel
        className={`${styles.panel} ${mainPanelOpacityClass} ${allSectionsExpanded ? styles.panelAllExpanded : ""}`}
        header={
          <div className={styles.header}>
            <div className={styles.headerTitleArea}>
              {/* Paw retains the legacy tooltip restore action. */}
              <CwdTooltip tooltip={titleBarTooltip} alwaysVisible>
                <div
                  className={`${styles.headerModIconButton} ${cwdTooltipsDisabled ? styles.headerModIconOff : styles.headerModIconReady}`}
                  role="button"
                  aria-pressed={cwdTooltipsDisabled}
                  onClick={() => {
                    if (!cwdTooltipsDisabled) {
                      return;
                    }

                    playSelectSound();
                    OnDisableCwdTooltipsToggle(false);
                  }}
                >
                  <img src={modIconSrc} className={styles.headerModIcon} alt="" />
                  {!cwdTooltipsDisabled && (
                    <img src={TitleBarHoverIconPath} className={styles.headerModIconHover} alt="" />
                  )}
                </div>
              </CwdTooltip>

              {/* Vanilla UI scale, exposed without dev mode. */}
              <CwdTooltip tooltip={scaleTooltip} alwaysVisible>
                <div
                  className={`${styles.headerScaleButton} ${interfaceScaleEnabled ? styles.headerScaleButtonActive : ""}`}
                  role="button"
                  aria-pressed={interfaceScaleEnabled}
                  onClick={() => {
                    playSelectSound();
                    OnToggleInterfaceScale(!interfaceScaleEnabled);
                  }}
                >
                  <img key={scaleIcon} src={scaleIcon} className={styles.headerScaleIcon} />
                </div>
              </CwdTooltip>

              {/* No tooltip wrapper while dragging; it flickers behind fast mouse moves. */}
              {panelDragging ? (
                <div
                  className={`${styles.headerModName} ${styles.headerModNameDragging}`}
                  onMouseDown={handlePanelDragStart}
                >
                  <span className={styles.headerTitleText}>{panelTitle}</span>
                  <img key={sortIconSrc} src={sortIconSrc} className={styles.headerSortIcon} alt="" />
                </div>
              ) : (
                <CwdTooltip tooltip={dragTitleTooltip}>
                  <div
                    className={styles.headerModName}
                    role="button"
                    tabIndex={0}
                    aria-label={dragTitleTooltip}
                    onMouseDown={(event) => handlePanelDragStart(event, cycleTitle)}
                    onKeyDown={(event) => {
                      if (event.key === "Enter" || event.key === " ") {
                        event.preventDefault();
                        cycleTitle();
                      }
                    }}
                  >
                    <span className={styles.headerTitleText}>{panelTitle}</span>
                    <img key={sortIconSrc} src={sortIconSrc} className={styles.headerSortIcon} alt="" />
                  </div>
                </CwdTooltip>
              )}
            </div>

            <CwdTooltip tooltip={panelCollapseTooltip}>
              <Button
                className={roundButtonHighlightStyle.button + " " + styles.headerCollapseButton}
                variant="icon"
                onSelect={onPanelCollapsedToggle}
                focusKey={VanillaComponentResolver.instance.FOCUS_DISABLED}
              >
                <img
                  src={
                    panelCollapsed
                      ? "Media/Glyphs/ThickStrokeArrowRight.svg"
                      : "Media/Glyphs/ThickStrokeArrowDown.svg"
                  }
                  className={styles.headerCollapseIcon}
                />
              </Button>
            </CwdTooltip>

            <Button
              className={roundButtonHighlightStyle.button + " " + styles.headerCloseButton}
              variant="icon"
              onSelect={onCloseClick}
              focusKey={VanillaComponentResolver.instance.FOCUS_DISABLED}
            >
              <img src="Media/Glyphs/Close.svg" className={styles.headerCloseIcon} />
            </Button>
          </div>
        }
      >
        {children}
        {!panelCollapsed && (panelDragging ? grip : (
          <CwdTooltip tooltip={dragGripTooltip}>{grip}</CwdTooltip>
        ))}
      </Panel>
    </div>
  );
};
