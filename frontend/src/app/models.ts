export interface TokenResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  userId: string;
  displayName: string;
  email: string;
}

export interface Client { id: string; name: string; email: string; companyName?: string | null; }
export interface Project {
  id: string; clientId: string; name: string; description?: string | null; status: string;
  startDate?: string | null; dueDate?: string | null;
}
export interface WorkTask { id: string; projectId: string; title: string; status: string; dueDate?: string | null; }
export interface InvoiceLine { id: string; description: string; quantity: number; unitPrice: number; lineTotal: number; }
export interface Invoice {
  id: string; clientId: string; invoiceNumber: string; issueDate: string; dueDate: string;
  status: string; lines: InvoiceLine[]; total: number;
}
