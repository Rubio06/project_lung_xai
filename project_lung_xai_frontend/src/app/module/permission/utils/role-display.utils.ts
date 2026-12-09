/** Iniciales del rol para su avatar: "Médico Residente" -> "MR" */
export function roleInitials(name: string): string {
    return name
        .split(/\s+/)
        .filter(Boolean)
        .slice(0, 2)
        .map((w) => w.charAt(0))
        .join('')
        .toUpperCase();
}
