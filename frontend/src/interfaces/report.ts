export interface Report {
  country: string;
  data: Record<string, string>;
  issues: { level: string; message: string }[];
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
