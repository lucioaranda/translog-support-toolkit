export interface Report {
  country: string;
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
}
export interface Issue {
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
