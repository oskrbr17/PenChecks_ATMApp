import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AtmStore } from '../../core/services/atm-store.service';

@Component({
  selector: 'app-account-cards',
  imports: [CurrencyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [':host { display: block; }'],
  template: `
    <section class="cards" aria-label="Accounts">
      @for (account of store.accounts(); track account.id) {
        <div class="card">
          <div class="name">{{ account.name }}</div>
          <div class="balance">{{ account.balance | currency }}</div>
        </div>
      }
    </section>
  `,
})
export class AccountCardsComponent {
  protected readonly store = inject(AtmStore);
}
