/** Wire contracts of the ATM API (camelCase JSON, see /swagger). */

export interface Account {
  id: string;
  name: string;
  balance: number;
}

export type TransactionType = 'Deposit' | 'Withdrawal' | 'TransferIn' | 'TransferOut';

export interface Transaction {
  id: string;
  accountId: string;
  type: TransactionType;
  amount: number;
  balanceAfter: number;
  timestamp: string;
  description: string;
}

export interface TransferResult {
  from: Account;
  to: Account;
  amount: number;
}

/** RFC 7807 problem details as returned by the API, plus its stable machine-readable `code`. */
export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
}
