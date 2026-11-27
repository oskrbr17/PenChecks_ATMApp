import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AtmAction, AtmStore } from '../../core/services/atm-store.service';
import { transferTargetsDiffer } from './validators';

@Component({
  selector: 'app-transaction-form',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [':host { display: block; }'],
  template: `
    <section class="panel" aria-labelledby="tx-heading">
      <h2 id="tx-heading">New transaction</h2>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="field">
          <label for="action">Action</label>
          <select id="action" formControlName="action">
            <option value="deposit">Deposit</option>
            <option value="withdraw">Withdraw</option>
            <option value="transfer">Transfer</option>
          </select>
        </div>

        <div class="field">
          <label for="account">{{ action() === 'transfer' ? 'From account' : 'Account' }}</label>
          <select id="account" formControlName="accountId">
            @for (account of store.accounts(); track account.id) {
              <option [value]="account.id">{{ account.name }}</option>
            }
          </select>
        </div>

        @if (action() === 'transfer') {
          <div class="field">
            <label for="to-account">To account</label>
            <select id="to-account" formControlName="toAccountId">
              @for (account of store.accounts(); track account.id) {
                <option [value]="account.id">{{ account.name }}</option>
              }
            </select>
          </div>
        }

        <div class="field">
          <label for="amount">Amount ($)</label>
          <input
            id="amount"
            type="number"
            inputmode="decimal"
            step="0.01"
            placeholder="0.00"
            autocomplete="off"
            formControlName="amount"
          />
        </div>

        <button type="submit" [disabled]="store.busy()">Submit</button>
      </form>

      <p
        class="message"
        role="status"
        aria-live="polite"
        [class.ok]="!validationMessage() && store.notice()?.kind === 'ok'"
        [class.error]="validationMessage() || store.notice()?.kind === 'error'"
      >
        {{ validationMessage() ?? store.notice()?.text }}
      </p>
    </section>
  `,
})
export class TransactionFormComponent {
  protected readonly store = inject(AtmStore);
  private readonly fb = inject(FormBuilder);

  protected readonly form = this.fb.group(
    {
      action: this.fb.nonNullable.control<AtmAction>('deposit'),
      accountId: this.fb.nonNullable.control(''),
      toAccountId: this.fb.nonNullable.control(''),
      amount: this.fb.control<number | null>(null, [
        Validators.required,
        Validators.min(0.01),
        Validators.pattern(/^\d+(\.\d{1,2})?$/),
      ]),
    },
    { validators: [transferTargetsDiffer] },
  );

  protected readonly action = toSignal(this.form.controls.action.valueChanges, { initialValue: 'deposit' as AtmAction });

  constructor() {
    // Keep the selects pointing at real accounts once they load, and default "to" to the other account.
    effect(() => {
      const accounts = this.store.accounts();
      if (accounts.length === 0) return;

      const { accountId, toAccountId } = this.form.getRawValue();
      const from = accounts.some((a) => a.id === accountId) ? accountId : accounts[0].id;
      const to =
        accounts.some((a) => a.id === toAccountId) && toAccountId !== from
          ? toAccountId
          : (accounts.find((a) => a.id !== from)?.id ?? from);

      this.form.patchValue({ accountId: from, toAccountId: to });
    });
  }

  protected validationMessage(): string | null {
    const amount = this.form.controls.amount;
    if (amount.touched || amount.dirty) {
      if (amount.hasError('required')) return 'Enter an amount.';
      if (amount.hasError('min')) return 'Amount must be greater than zero.';
      if (amount.hasError('pattern')) return 'Use at most two decimal places.';
    }
    if (this.form.hasError('sameAccount')) return 'Choose two different accounts.';
    return null;
  }

  protected async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.store.busy()) return;

    const { action, accountId, toAccountId, amount } = this.form.getRawValue();
    const ok = await this.store.execute({ action, accountId, toAccountId, amount: amount as number });
    if (ok) this.form.controls.amount.reset(null);
  }
}
