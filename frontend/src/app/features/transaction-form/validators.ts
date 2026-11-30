import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export const transferTargetsDiffer: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const action = group.get('action')?.value;
  const from = group.get('accountId')?.value;
  const to = group.get('toAccountId')?.value;
  return action === 'transfer' && from && from === to ? { sameAccount: true } : null;
};
