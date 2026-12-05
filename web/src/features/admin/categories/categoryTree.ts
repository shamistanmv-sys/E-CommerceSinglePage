import type { AdminCategoryTree } from '@/types/api'

export interface FlatCategory {
  id: string
  name: string
  depth: number
  isActive: boolean
}

/** Depth-first list of the tree, for <select> options ("— Child" indentation). */
export function flattenCategories(tree: AdminCategoryTree[], depth = 0): FlatCategory[] {
  return tree.flatMap((node) => [
    { id: node.id, name: node.name, depth, isActive: node.isActive },
    ...flattenCategories(node.children, depth + 1),
  ])
}

export function findCategory(tree: AdminCategoryTree[], id: string): AdminCategoryTree | undefined {
  for (const node of tree) {
    if (node.id === id) return node
    const found = findCategory(node.children, id)
    if (found) return found
  }
  return undefined
}

/** The category itself and all its descendants: they cannot become its parent (cycle). */
export function selfAndDescendantIds(tree: AdminCategoryTree[], id: string): Set<string> {
  const ids = new Set<string>()
  const collect = (node: AdminCategoryTree) => {
    ids.add(node.id)
    node.children.forEach(collect)
  }
  const root = findCategory(tree, id)
  if (root) collect(root)
  return ids
}

export const indentLabel = (category: FlatCategory) => `${'   '.repeat(category.depth)}${category.depth ? '└ ' : ''}${category.name}`
