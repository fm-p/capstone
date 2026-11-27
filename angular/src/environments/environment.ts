export const environment = {
    production: false,
    appConfig: 'appconfig.json',
    devAccounts: [
        { group: 'Simple sample (FPMS_Simple)', label: 'Abi (owner)', farmCode: 'rkabubba-aqua', userName: 'arkabubba', password: 'Fpms@2026' },
        { group: 'Simple sample (FPMS_Simple)', label: 'Sam (owner)', farmCode: 'rkabubba-aqua', userName: 'samsedel', password: 'Fpms@2026' },
        { group: 'Simple sample (FPMS_Simple)', label: 'Kim (tech)', farmCode: 'rkabubba-aqua', userName: 'konacsus', password: 'Fpms@2026' },
        { group: 'Simple sample (FPMS_Simple)', label: 'Far (tech)', farmCode: 'rkabubba-aqua', userName: 'filusyam', password: 'Fpms@2026' },
        { group: 'Logbook sample (FPMS_Logbook)', label: 'Iba (owner)', farmCode: 'logbook-farm', userName: 'iabi', password: 'Fpms@2026' },
        { group: 'Logbook sample (FPMS_Logbook)', label: 'Mas (owner)', farmCode: 'logbook-farm', userName: 'msam', password: 'Fpms@2026' },
        { group: 'Logbook sample (FPMS_Logbook)', label: 'Mik (tech)', farmCode: 'logbook-farm', userName: 'mkim', password: 'Fpms@2026' },
        { group: 'Logbook sample (FPMS_Logbook)', label: 'Raf (tech)', farmCode: 'logbook-farm', userName: 'rfar', password: 'Fpms@2026' },
        { group: 'Farmi (FPMS_Scenarios)', label: 'Raf (owner)', farmCode: 'farmi', userName: 'rafah', password: 'Fpms@2026' },
        { group: 'Farmi (FPMS_Scenarios)', label: 'Har (owner)', farmCode: 'farmi', userName: 'haraff', password: 'Fpms@2026' },
        { group: 'Farmi (FPMS_Scenarios)', label: 'May (tech)', farmCode: 'farmi', userName: 'maysuli', password: 'Fpms@2026' },
        { group: 'Farmi (FPMS_Scenarios)', label: 'Yam (tech)', farmCode: 'farmi', userName: 'yamilus', password: 'Fpms@2026' },
        { group: 'System Administrator', label: 'Admin', farmCode: '', userName: 'admin', password: 'Fpms@2026' },
    ] as DevAccount[],
};

export interface DevAccount {
    group: string;
    label: string;
    farmCode: string;
    userName: string;
    password: string;
}
