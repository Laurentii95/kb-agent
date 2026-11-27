/**
 * An entry of the sidebar, also offered by the command palette.
 */
export interface MenuItem {
  /**
   * The translation key of the label.
   */
  readonly label: string;

  /**
   * The Material Symbols name of the icon.
   */
  readonly icon: string;

  /**
   * The absolute path of the page.
   */
  readonly path: string;
}
