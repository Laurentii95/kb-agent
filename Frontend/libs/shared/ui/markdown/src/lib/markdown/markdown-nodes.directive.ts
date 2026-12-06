import { Directive } from '@angular/core';
import { MarkdownNode } from '../markdown-node';

/**
 * The context of a template that renders a list of markdown nodes.
 */
export interface MarkdownNodesContext {
  $implicit: readonly MarkdownNode[];
}

/**
 * Types the context of the template that renders a list of markdown nodes, so its nodes are checked by the compiler.
 */
@Directive({ selector: '[kbMarkdownNodes]' })
export class MarkdownNodesDirective {
  /**
   * Tells the template compiler the type of the context of the template.
   *
   * @param _directive The directive on the template.
   * @param context The context of the template.
   * @returns Always `true`: the context is the list of nodes to render.
   */
  public static ngTemplateContextGuard(
    _directive: MarkdownNodesDirective,
    context: MarkdownNodesContext,
  ): context is MarkdownNodesContext {
    return Array.isArray(context.$implicit);
  }
}
