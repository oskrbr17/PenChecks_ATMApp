import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Transaction } from '../../core/models/atm.models';
import { AtmStore } from '../../core/services/atm-store.service';

@Component({
  selector: 'app-transaction-history',
  imports: [CurrencyPipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [':host { display: block; }'],
  template: `
    <section class="panel" aria-labelledby="history-heading">
      <div class="history-head">
        <h2 id="history-heading">History</h2>
        <select #picker aria-label="Account history to show" (change)="store.selectAccount(picker.value)">
          @for (account of store.accounts(); track account.id) {
            <option [value]="account.id" [selected]="account.id === store.selectedAccountId()">
              {{ account.name }}
            </option>
          }
        </select>
      </div>

      <table>
        <thead>
          <tr>
            <th>Date</th>
            <th>Description</th>
            <th class="num">Amount</th>
            <th class="num">Balance</th>
          </tr>
        </thead>
        <tbody>
          @for (tx of store.history(); track tx.id) {
            <tr>
              <td>{{ tx.timestamp | date: 'medium' }}</td>
              <td>{{ tx.description }}</td>
              <td class="num" [class.credit]="isCredit(tx)" [class.debit]="!isCredit(tx)">
                {{ isCredit(tx) ? '+' : '−' }}{{ tx.amount | currency }}
              </td>
              <td class="num">{{ tx.balanceAfter | currency }}</td>
            </tr>
          }
        </tbody>
      </table>

      @if (store.history().length === 0) {
        <p>No transactions yet.</p>
      }
    </section>
  `,
})
export class TransactionHistoryComponent {
  protected readonly store = inject(AtmStore);

  protected isCredit(tx: Transaction): boolean {
    return tx.type === 'Deposit' || tx.type === 'TransferIn';
  }
}
