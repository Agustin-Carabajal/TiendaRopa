export function leer(clave) {
    return localStorage.getItem(clave);
}

export function guardar(clave, valor) {
    localStorage.setItem(clave, valor);
}
