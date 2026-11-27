import { Component, inject } from '@angular/core';
import { AtmStore } from './core/services/atm-store.service';
import { AccountCardsComponent } from './features/account-cards/account-cards.component';
import { TransactionFormComponent } from './features/transaction-form/transaction-form.component';
import { TransactionHistoryComponent } from './features/transaction-history/transaction-history.component';

@Component({
  selector: 'app-root',
  imports: [AccountCardsComponent, TransactionFormComponent, TransactionHistoryComponent],
  template: `
    <main>
      <h1>ATM</h1>
      <app-account-cards />
      <app-transaction-form />
      <app-transaction-history />
    </main>
  `,
})
export class AppComponent {
  constructor() {
    void inject(AtmStore).load();
  }
}
