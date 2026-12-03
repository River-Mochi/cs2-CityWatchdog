// File: src/UI/src/components/favorites/favoriteButton.tsx
// Purpose: Renders the Mini HUD favorite marker used by notification rows.

import { CwdTooltip } from "../panel/notification-panel/notificationPanelFrame";
import { playSelectSound } from "../../utils/uiSound";
import { FavoriteStarIcon } from "./favoriteStarIcon";
import styles from "./favoriteButton.module.scss";

interface FavoriteButtonProps {
    favorite: boolean;
    onToggle: () => void;
    tooltip: string;
}

export const FavoriteButton = ({ favorite, onToggle, tooltip }: FavoriteButtonProps) => {
    const stateClass = favorite ? styles.favoriteButtonActive : styles.favoriteButtonInactive;

    return (
        <CwdTooltip tooltip={tooltip}>
            <button
                type="button"
                className={`${styles.favoriteButton} ${stateClass}`}
                aria-label={tooltip}
                aria-pressed={favorite}
                onMouseDown={(event) => event.stopPropagation()}
                onClick={(event) => {
                    event.stopPropagation();
                    playSelectSound();
                    onToggle();
                }}
            >
                <FavoriteStarIcon />
            </button>
        </CwdTooltip>
    );
};
