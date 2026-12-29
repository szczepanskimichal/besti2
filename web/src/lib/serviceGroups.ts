import type { Service } from "@/lib/types";

// The firm's own headings (Vipper, Bryn, Negler …) in alphabetical order; services without one come last,
// without a heading. A firm with no headings at all gets one group, so its page looks just like before
export function groupServices<T extends Pick<Service, "category">>(services: T[]): { category: string | null; services: T[] }[] {
    const groups = new Map<string, T[]>();
    const rest: T[] = [];
    for (const service of services) {
        const category = service.category?.trim();
        if (category) {
            groups.set(category, [...(groups.get(category) ?? []), service]);
        } else {
            rest.push(service);
        }
    }
    const named = [...groups.entries()]
        .sort(([a], [b]) => a.localeCompare(b, "nb"))
        .map(([category, list]) => ({ category: category as string | null, services: list }));
    return rest.length > 0 ? [...named, { category: null, services: rest }] : named;
}

// For the "Kategori" field: the headings the firm already uses
export function serviceCategories(services: Pick<Service, "category">[]): string[] {
    return [...new Set(services.map((s) => s.category?.trim()).filter((c): c is string => !!c))].sort((a, b) => a.localeCompare(b, "nb"));
}
