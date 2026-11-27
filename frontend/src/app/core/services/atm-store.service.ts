import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Account, Transaction } from '../models/atm.models';
import { AtmApiService } from './atm-api.service';

export type AtmAction = 'deposit' | 'withdraw' | 'transfer';

export interface AtmCommand {
  action: AtmAction;
  accountId: string;
  toAccountId: string;
  amount: number;
}

export interface Notice {
  kind: 'ok' | 'error';
  text: string;
}

const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

/**
 * Single source of truth for UI state, exposed as read-only signals. Components stay presentational:
 * they read signals and call methods here; only this class talks to the API and handles failures.
 */
@Injectable({ providedIn: 'root' })
export class AtmStore {
  private readonly api = inject(AtmApiService);

  private readonly _accounts = signal<Account[]>([]);
  private readonly _selectedAccountId = signal<string | null>(null);
  private readonly _history = signal<Transaction[]>([]);
  private readonly _busy = signal(false);
  private readonly _notice = signal<Notice | null>(null);

  readonly accounts = this._accounts.asReadonly();
  readonly selectedAccountId = this._selectedAccountId.asReadonly();
  readonly history = this._history.asReadonly();
  readonly busy = this._busy.asReadonly();
  readonly notice = this._notice.asReadonly();

  load(): Promise<boolean> {
    return this.run(async () => {
      await this.refreshAccounts();
      if (this._selectedAccountId() === null) {
        this._selectedAccountId.set(this._accounts()[0]?.id ?? null);
      }
      await this.refreshHistory();
    });
  }

  selectAccount(accountId: string): Promise<boolean> {
    this._selectedAccountId.set(accountId);
    return this.run(() => this.refreshHistory());
  }

  /** Runs a deposit, withdrawal or transfer. Resolves to true on success; failures surface via {@link notice}. */
  execute(command: AtmCommand): Promise<boolean> {
    this._notice.set(null);
    return this.run(async () => {
      switch (command.action) {
        case 'deposit':
          await firstValueFrom(this.api.deposit(command.accountId, command.amount));
          break;
        case 'withdraw':
          await firstValueFrom(this.api.withdraw(command.accountId, command.amount));
          break;
        case 'transfer':
          await firstValueFrom(this.api.transfer(command.accountId, command.toAccountId, command.amount));
          break;
      }

      this._notice.set({ kind: 'ok', text: `${money.format(command.amount)} ${command.action} completed.` });
      await this.refreshAccounts();
      await this.refreshHistory();
    });
  }

  private async refreshAccounts(): Promise<void> {
    this._accounts.set(await firstValueFrom(this.api.getAccounts()));
  }

  private async refreshHistory(): Promise<void> {
    const id = this._selectedAccountId();
    this._history.set(id ? await firstValueFrom(this.api.getTransactions(id)) : []);
  }

  private async run(work: () => Promise<void>): Promise<boolean> {
    this._busy.set(true);
    try {
      await work();
      return true;
    } catch (error) {
      this._notice.set({ kind: 'error', text: error instanceof Error ? error.message : 'Unexpected error.' });
      return false;
    } finally {
      this._busy.set(false);
    }
  }
}
