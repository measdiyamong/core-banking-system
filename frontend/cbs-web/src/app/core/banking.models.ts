export interface StaffLoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  roles: string[];
}

export interface Customer {
  id: string;
  customerNumber: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  status: string;
  createdAt: string;
}

export interface BankAccount {
  id: string;
  accountNumber: string;
  customerId: string;
  currencyCode: string;
  status: string;
  balance: number;
  openedAt: string;
  closedAt?: string | null;
}

export interface BankingTransaction {
  id: string;
  reference: string;
  type: string;
  status: string;
  sourceAccountId?: string;
  destinationAccountId?: string;
  amount: number;
  currencyCode: string;
  description: string;
  createdAt: string;
  reversalOfTransactionId?: string | null;
  reversedByTransactionId?: string | null;
}

export interface KycDocument {
  id: string;
  customerId: string;
  documentType: string;
  referenceCode: string;
  issuedOn?: string | null;
  expiresOn?: string | null;
  status: string;
  recordedAt: string;
  reviewedAt?: string | null;
  reviewedBy?: string | null;
}

export interface StatementLine {
  reference: string;
  type: string;
  debit: number;
  credit: number;
  balance: number;
  currencyCode: string;
  description: string;
  postedAt: string;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}
