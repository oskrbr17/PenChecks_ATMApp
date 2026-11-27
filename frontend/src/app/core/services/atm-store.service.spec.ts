import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ApiError } from '../interceptors/api-error.interceptor';
import { Account } from '../models/atm.models';
import { AtmApiService } from './atm-api.service';
import { AtmStore } from './atm-store.service';

describe('AtmStore', () => {
  const checking: Account = { id: 'checking', name: 'Checking', balance: 1000 };
  let api: jasmine.SpyObj<AtmApiService>;
  let store: AtmStore;

  beforeEach(() => {
    api = jasmine.createSpyObj<AtmApiService>('AtmApiService', [
      'getAccounts',
      'getTransactions',
      'deposit',
      'withdraw',
      'transfer',
    ]);
    api.getAccounts.and.returnValue(of([checking]));
    api.getTransactions.and.returnValue(of([]));

    TestBed.configureTestingModule({ providers: [{ provide: AtmApiService, useValue: api }] });
    store = TestBed.inject(AtmStore);
  });

  it('load() fetches accounts and selects the first one', async () => {
    await store.load();

    expect(store.accounts()).toEqual([checking]);
    expect(store.selectedAccountId()).toBe('checking');
    expect(api.getTransactions).toHaveBeenCalledWith('checking');
  });

  it('execute() calls the API, reports success and reloads state', async () => {
    api.deposit.and.returnValue(of({ ...checking, balance: 1050 }));
    await store.load();

    const ok = await store.execute({ action: 'deposit', accountId: 'checking', toAccountId: '', amount: 50 });

    expect(ok).toBeTrue();
    expect(api.deposit).toHaveBeenCalledWith('checking', 50);
    expect(store.notice()?.kind).toBe('ok');
    expect(api.getAccounts).toHaveBeenCalledTimes(2);
    expect(store.busy()).toBeFalse();
  });

  it('execute() surfaces the server error message instead of throwing', async () => {
    api.withdraw.and.returnValue(throwError(() => new ApiError('Insufficient funds.', 'insufficient_funds', 422)));
    await store.load();

    const ok = await store.execute({ action: 'withdraw', accountId: 'checking', toAccountId: '', amount: 5000 });

    expect(ok).toBeFalse();
    expect(store.notice()).toEqual({ kind: 'error', text: 'Insufficient funds.' });
    expect(store.busy()).toBeFalse();
  });
});
