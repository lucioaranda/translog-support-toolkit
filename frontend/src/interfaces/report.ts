interface Profile {
  countryCode?: string | null;
  authority?: string | null;
}
export interface Report extends Profile {
  service?: string | null;
  analysisIncomplete?: boolean;
  country: string;
  dgi?: {
    signatures?: DgiSignature[];
    documents: {
      kind: string;
      identity: string;
      fields: Fields;
      items: Fields[];
      references: Fields[];
    }[];
    results: Fields[];
  };
  sii?: SiiData;
  sifen?: SifenData;
  data: Record<string, string>;
  issues: Issue[];
  arca?: { results: string[]; vouchers: Voucher[] };
  xml: string;
}
export interface Row {
  field: string;
  original: string | null;
  compared: string | null;
  status: string;
  description: string;
}
export interface Result {
  original: Report;
  compared?: Report;
  rows?: Row[];
  fiscal?: Row[];
}
export interface Issue extends Profile {
  disposition?:
    "blocker" | "rejection" | "warning" | "unverified" | "information";
  ruleId?: string | null;
  severity?: "error" | "warning" | "success" | "info";
  kind?: string | null;
  translogLocation?: string | null;
  databaseField?: string | null;
  level: string;
  message: string;
  number?: string;
  category?: string;
  field?: string;
  path?: string;
  value?: string;
  expected?: string;
  code?: string;
  description?: string;
  cause?: string;
  recommendation?: string;
  source?: string;
  origin?: string;
  cdc?: string;
  item?: number;
}
export interface Voucher {
  number: string;
  path: string;
  fields: Record<string, string>;
  type?: { name: string; group: string; kind: string };
  vatName?: string;
  allowed: string[];
  links: { path: string; fields: Record<string, string>; typeName?: string }[];
}
export interface CatalogItem {
  entry: {
    code: string;
    category: string;
    fields: string;
    description: string;
    level: string;
    scope: string;
  };
  guide: { cause: string; recommendation: string };
  source: string;
}
export type Fields = Record<string, string>;
export interface SifenData {
  documents: {
    version: string;
    type: string;
    number: string;
    cdc: string;
    fields: Fields;
    items: Fields[];
    links: Fields[];
    parts: { field: string; actual: string; expected: string }[];
    checks: string[];
    skipped: string[];
  }[];
  results: {
    code: string;
    message: string;
    state: string;
    cdc: string;
    protocol: string;
    date: string;
    scope: string;
    outcome: string;
  }[];
}
export interface SiiData {
  results: Fields[];
  documents: {
    number: string;
    type: string;
    data: Fields;
    items: Fields[];
    taxes: Fields[];
    links: Fields[];
    checks: string[];
    skipped: string[];
  }[];
}

export type SignatureState =
  | "Verificado"
  | "Invalido"
  | "NoVerificado"
  | "NoAplicable"
  | "Ausente"
  | "PerfilNoSoportado"
  | "Indeterminado";
export interface DgiSignature {
  document: string;
  count: number;
  reason: string;
  algorithm?: string | null;
  structure: SignatureState;
  coverage: SignatureState;
  profile: SignatureState;
  documentIntegrity: SignatureState;
  signatureIntegrity: SignatureState;
  certificateTime: SignatureState;
  trust: SignatureState;
  revocation: SignatureState;
  signerIdentity: SignatureState;
  authorization: SignatureState;
}
