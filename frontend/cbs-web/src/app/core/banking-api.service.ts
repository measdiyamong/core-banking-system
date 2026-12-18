import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  BankAccount,
  BankingTransaction,
  Customer,
  KycDocument,
  StatementLine
} from './banking.models';

@Injectable({ providedIn: 'root' })
export class BankingApiService {
  private readonly baseUrl = '/api/v1';

  constructor(private readonly http: HttpClient) {}

  customers(): Observable<Customer[]> {
    return this.http.get<Customer[]>(`${this.baseUrl}/customers`);
  }

  registerCustomer(request: Pick<Customer, 'fullName' | 'email' | 'phoneNumber'>): Observable<Customer> {
    return this.http.post<Customer>(`${this.baseUrl}/customers`, request);
  }

  openAccount(customerId: string, currencyCode: string): Observable<BankAccount> {
    return this.http.post<BankAccount>(`${this.baseUrl}/accounts`, { customerId, currencyCode });
  }

  accounts(): Observable<BankAccount[]> {
    return this.http.get<BankAccount[]>(`${this.baseUrl}/accounts`);
  }

  closeAccount(accountId: string): Observable<BankAccount> {
    return this.http.post<BankAccount>(`${this.baseUrl}/accounts/${accountId}/close`, null);
  }

  kycDocuments(customerId: string): Observable<KycDocument[]> {
    return this.http.get<KycDocument[]>(`${this.baseUrl}/customers/${customerId}/kyc-documents`);
  }

  addKycDocument(
    customerId: string,
    document: Pick<KycDocument, 'documentType' | 'referenceCode' | 'issuedOn' | 'expiresOn'>
  ): Observable<KycDocument> {
    return this.http.post<KycDocument>(
      `${this.baseUrl}/customers/${customerId}/kyc-documents`,
      document
    );
  }

  reviewKycDocument(documentId: string, verified: boolean): Observable<KycDocument> {
    return this.http.post<KycDocument>(
      `${this.baseUrl}/kyc-documents/${documentId}/review`,
      { verified }
    );
  }

  statement(accountId: string): Observable<StatementLine[]> {
    return this.http.get<StatementLine[]>(`${this.baseUrl}/accounts/${accountId}/statement`);
  }

  transactions(): Observable<BankingTransaction[]> {
    return this.http.get<BankingTransaction[]>(`${this.baseUrl}/transactions`);
  }

  deposit(accountId: string, amount: number, currencyCode: string, idempotencyKey: string): Observable<BankingTransaction> {
    return this.http.post<BankingTransaction>(
      `${this.baseUrl}/transactions/deposits`,
      { accountId, amount, currencyCode, description: 'Staff deposit' },
      { headers: this.idempotencyHeaders(idempotencyKey) }
    );
  }

  withdraw(accountId: string, amount: number, currencyCode: string, idempotencyKey: string): Observable<BankingTransaction> {
    return this.http.post<BankingTransaction>(
      `${this.baseUrl}/transactions/withdrawals`,
      { accountId, amount, currencyCode, description: 'Staff withdrawal' },
      { headers: this.idempotencyHeaders(idempotencyKey) }
    );
  }

  transfer(
    sourceAccountId: string,
    destinationAccountId: string,
    amount: number,
    currencyCode: string,
    idempotencyKey: string
  ): Observable<BankingTransaction> {
    return this.http.post<BankingTransaction>(
      `${this.baseUrl}/transactions/transfers`,
      { sourceAccountId, destinationAccountId, amount, currencyCode, description: 'Internal transfer' },
      { headers: this.idempotencyHeaders(idempotencyKey) }
    );
  }

  reverseTransaction(
    transactionId: string,
    reason: string,
    idempotencyKey: string
  ): Observable<BankingTransaction> {
    return this.http.post<BankingTransaction>(
      `${this.baseUrl}/transactions/${transactionId}/reverse`,
      { reason },
      { headers: this.idempotencyHeaders(idempotencyKey) }
    );
  }

  private idempotencyHeaders(key: string): HttpHeaders {
    return new HttpHeaders({ 'Idempotency-Key': key });
  }
}
