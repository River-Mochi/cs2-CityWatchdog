// File: src/UI/src/components/checkbox/checkbox.tsx
// Purpose: Small checkbox control used by City Watchdog panel rows.

import { Icon } from "cs2/ui";
import { CwdTooltip } from "../panel/notification-panel/notificationPanelFrame";
import { playSelectSound } from "../../utils/uiSound";
import styles from "./checkbox.module.scss";

interface CheckboxProps {
    isChecked: boolean;
    onValueToggle: (newVal: boolean) => void;
    tooltip: string;
}

export const Checkbox = ({ isChecked, onValueToggle, tooltip }: CheckboxProps) => {
    const checkmarkSrc = "Media/Glyphs/Checkmark.svg";

    return (
        <CwdTooltip tooltip={tooltip}>
            <button
                type="button"
                className={styles.checkboxContainer}
                aria-label={tooltip}
                aria-pressed={isChecked}
                onClick={() => { playSelectSound(); onValueToggle(!isChecked); }}
            >
                {isChecked && <Icon
                    src={checkmarkSrc}
                    className={styles.checkmarkIcon}
                    tinted={true} />
                }
            </button>
        </CwdTooltip>
    );
};
