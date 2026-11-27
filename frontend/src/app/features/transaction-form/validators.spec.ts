import { FormControl, FormGroup } from '@angular/forms';
import { transferTargetsDiffer } from './validators';

describe('transferTargetsDiffer', () => {
  const group = (action: string, from: string, to: string) =>
    new FormGroup({
      action: new FormControl(action),
      accountId: new FormControl(from),
      toAccountId: new FormControl(to),
    });

  it('rejects a transfer to the same account', () => {
    expect(transferTargetsDiffer(group('transfer', 'checking', 'checking'))).toEqual({ sameAccount: true });
  });

  it('accepts a transfer between different accounts', () => {
    expect(transferTargetsDiffer(group('transfer', 'checking', 'savings'))).toBeNull();
  });

  it('ignores the target account for deposits and withdrawals', () => {
    expect(transferTargetsDiffer(group('deposit', 'checking', 'checking'))).toBeNull();
  });
});
