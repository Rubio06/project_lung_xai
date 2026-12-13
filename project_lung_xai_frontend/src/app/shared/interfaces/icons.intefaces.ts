export const ICONS: Record<string, string> = {
    // Respaldo: se usa cuando el nombre recibido (ej. icon_name de la BD) no existe en ICONS
    default: 'M12 21a9 9 0 100-18 9 9 0 000 18z',

    // Roles y permisos: llave
    permissions: 'M15 7a2 2 0 012 2m4 0a6 6 0 01-7.743 5.743L11 17H9v2H7v2H4a1 1 0 01-1-1v-2.586a1 1 0 01.293-.707l5.964-5.964A6 6 0 1121 9z',

    // Auditoria: escudo con reloj
    audit: 'M12 3L4 6v6c0 4.5 3.4 8.3 8 9 4.6-.7 8-4.5 8-9V6l-8-3zM12 8v4l2.5 1.5',

    bell: 'M15 17h5l-1.4-1.4A2 2 0 0118 14.2V11a6 6 0 10-12 0v3.2a2 2 0 01-.6 1.4L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9',

    user: 'M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z',

    // Bandeja de trabajo: bandeja de entrada
    worklist: 'M22 12h-6l-2 3h-4l-2-3H2M5.45 5.11L2 12v6a2 2 0 002 2h16a2 2 0 002-2v-6l-3.45-6.89A2 2 0 0016.76 4H7.24a2 2 0 00-1.79 1.11z',

    // Casos: carpeta con microscopio (muestra + analisis)
    cases: 'M3 7a2 2 0 012-2h4l2 2h8a2 2 0 012 2v9a2 2 0 01-2 2H5a2 2 0 01-2-2V7zM10 11.5h4M12 11.5v5M9.5 16.5h5',

    hamburges: 'M4 6h16M4 12h16M4 18h16',

    dasboard: 'M3 9.5L12 3l9 6.5V20a1 1 0 01-1 1h-5v-6H9v6H4a1 1 0 01-1-1V9.5z',

    prediction: 'M12 4v12m0 0l-4-4m4 4l4-4M4 20h16',

    historic:
        'M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2m-6 8h6m-6 4h6',

    patient:
        'M17 20h5v-2a4 4 0 00-3-3.87M9 20H4v-2a4 4 0 013-3.87m6-5.13a4 4 0 11-8 0 4 4 0 018 0zm6 2a4 4 0 10-8 0',

    report: 'M9 17v-2a2 2 0 012-2h2a2 2 0 012 2v2m-9 4h14a2 2 0 002-2V7a2 2 0 00-2-2h-3.5l-2-2h-5l-2 2H5a2 2 0 00-2 2v12a2 2 0 002 2z',

    stadistic:
        'M9 19V6l12-3v13M9 19c0 1.1-1.34 2-3 2s-3-.9-3-2 1.34-2 3-2 3 .9 3 2zm12-3c0 1.1-1.34 2-3 2s-3-.9-3-2 1.34-2 3-2 3 .9 3 2z',

    // Usuario dentro de un circulo (distinto de "patient", que es un grupo de personas)
    userSideBar:
        'M5.121 17.804A13.937 13.937 0 0112 16c2.5 0 4.847.655 6.879 1.804M15 10a3 3 0 11-6 0 3 3 0 016 0zm6 2a9 9 0 11-18 0 9 9 0 0118 0z',

    config: 'M10.325 4.317a1 1 0 011.35-.936l.732.293a1 1 0 001.286-.53l.334-.75a1 1 0 011.83 0l.334.75a1 1 0 001.286.53l.732-.293a1 1 0 011.35.936l-.08.79a1 1 0 00.79 1.09l.77.19a1 1 0 010 1.94l-.77.19a1 1 0 00-.79 1.09l.08.79a1 1 0 01-1.35.936l-.732-.293a1 1 0 00-1.286.53l-.334.75a1 1 0 01-1.83 0l-.334-.75a1 1 0 00-1.286-.53l-.732.293a1 1 0 01-1.35-.936l.08-.79a1 1 0 00-.79-1.09l-.77-.19a1 1 0 010-1.94l.77-.19a1 1 0 00.79-1.09l-.08-.79zM15 12a3 3 0 11-6 0 3 3 0 016 0z',

    logout: 'M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1',

    danger: 'M10 14l2-2m0 0l2-2m-2 2l-2-2m2 2l2 2m7-2a9 9 0 11-18 0 9 9 0 0118 0z',

    warning: 'M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z',

    mail: 'M3 8l7.89 5.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z',

    'chevron-down': 'M19 9l-7 7-7-7',

    'chevron-left': 'M15 19l-7-7 7-7',

    'chevron-right': 'M9 5l7 7-7 7',

    calendar: 'M8 7V3m8 4V3m-9 8h10M5 21h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v12a2 2 0 002 2z',

    clock: 'M12 8v4l3 2m6-2a9 9 0 11-18 0 9 9 0 0118 0z',

    plus: 'M12 5v14m-7-7h14',

    expand: 'M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5',

    compress: 'M9 4v5H4M15 4v5h5M9 20v-5H4M15 20v-5h5',

    arrowLeft:'M10 19l-7-7m0 0l7-7m-7 7h18',

    check: 'M5 13l4 4L19 7',

    success: 'M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z',
};

