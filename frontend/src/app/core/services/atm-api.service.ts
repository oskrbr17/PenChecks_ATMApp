import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Account, Transaction, TransferResult } from '../models/atm.models';

/**
 * Thin typed HTTP client. The base URL is relative: in development `ng serve` proxies /api to the
 * .NET API (proxy.conf.json); in production the API serves this app, so it is same-origin.
 */
@Injectable({ providedIn: 'root' })
export class AtmApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/v1';

  getAccounts(): Observable<Account[]> {
    return this.http.get<Account[]>(`${this.base}/accounts`);
  }

  getTransactions(accountId: string): Observable<Transaction[]> {
    return this.http.get<Transaction[]>(`${this.base}/accounts/${encodeURIComponent(accountId)}/transactions`);
  }

  deposit(accountId: string, amount: number): Observable<Account> {
    return this.http.post<Account>(`${this.base}/accounts/${encodeURIComponent(accountId)}/deposit`, { amount });
  }

  withdraw(accountId: string, amount: number): Observable<Account> {
    return this.http.post<Account>(`${this.base}/accounts/${encodeURIComponent(accountId)}/withdraw`, { amount });
  }

  transfer(fromAccountId: string, toAccountId: string, amount: number): Observable<TransferResult> {
    return this.http.post<TransferResult>(`${this.base}/transfers`, { fromAccountId, toAccountId, amount });
  }
}
