import { HttpErrorResponse } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { AuthService } from '../core/auth.service';
import { BankingApiService } from '../core/banking-api.service';
import {
  BankAccount,
  BankingTransaction,
  Customer,
  KycDocument,
  ProblemDetails,
  StatementLine
} from '../core/banking.models';

@Component({
  selector: 'app-dashboard',
  imports: [DecimalPipe, ReactiveFormsModule],
  templateUrl: './dashboard.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './dashboard.component.css'
})
export class DashboardComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);

  readonly customers = signal<Customer[]>([]);
  readonly accounts = signal<BankAccount[]>([]);
  readonly transactions = signal<BankingTransaction[]>([]);
  readonly kycDocuments = signal<KycDocument[]>([]);
  readonly statement = signal<StatementLine[]>([]);
  readonly selectedStatementAccount = signal('');
  readonly selectedKycCustomer = signal('');
  readonly loading = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly notice = signal('');
  readonly canCloseAccount = computed(() =>
    this.auth.hasAnyRole('SystemAdministrator', 'BranchManager')
  );
  readonly canReverseTransaction = computed(() =>
    this.auth.hasAnyRole('SystemAdministrator', 'BranchManager')
  );
  readonly canAddKyc = computed(() =>
    this.auth.hasAnyRole('SystemAdministrator', 'Teller', 'CustomerServiceOfficer')
  );
  readonly canReviewKyc = computed(() =>
    this.auth.hasAnyRole('SystemAdministrator', 'BranchManager')
  );

  readonly customerForm = this.formBuilder.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(320)]],
    phoneNumber: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(40)]]
  });

  readonly accountForm = this.formBuilder.nonNullable.group({
    customerId: ['', Validators.required],
    currencyCode: ['USD', [Validators.required, Validators.pattern(/^[A-Za-z]{3}$/)]]
  });

  readonly depositForm = this.formBuilder.nonNullable.group({
    accountId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.0001)]]
  });

  readonly withdrawalForm = this.formBuilder.nonNullable.group({
    accountId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.0001)]]
  });

  readonly transferForm = this.formBuilder.nonNullable.group({
    sourceAccountId: ['', Validators.required],
    destinationAccountId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.0001)]]
  });

  readonly kycForm = this.formBuilder.nonNullable.group({
    documentType: ['Passport', [Validators.required, Validators.maxLength(40)]],
    referenceCode: ['SYNTH-', [
      Validators.required,
      Validators.maxLength(64),
      Validators.pattern(/^SYNTH-[A-Za-z0-9-]+$/)
    ]],
    issuedOn: [''],
    expiresOn: ['']
  });

  readonly reversalForm = this.formBuilder.nonNullable.group({
    transactionId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(500)]]
  });

  private depositKey: string | null = null;
  private depositRequestSignature = '';
  private withdrawalKey: string | null = null;
  private withdrawalRequestSignature = '';
  private transferKey: string | null = null;
  private transferRequestSignature = '';
  private reversalKey: string | null = null;
  private reversalRequestSignature = '';

  constructor(
    private readonly api: BankingApiService,
    private readonly auth: AuthService,
    private readonly router: Router
  ) {}

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({
      customers: this.api.customers(),
      accounts: this.api.accounts(),
      transactions: this.api.transactions()
    }).subscribe({
      next: result => {
        this.customers.set(result.customers);
        this.accounts.set(result.accounts);
        this.transactions.set(result.transactions);
        const kycCustomerId = this.selectedKycCustomer() || result.customers[0]?.id || '';
        this.selectedKycCustomer.set(kycCustomerId);
        if (kycCustomerId) {
          this.loadKycDocuments(kycCustomerId);
        } else {
          this.kycDocuments.set([]);
        }
        if (!this.selectedStatementAccount() && result.accounts.length) {
          this.selectedStatementAccount.set(result.accounts[0].id);
          this.loadStatement(result.accounts[0].id);
        }
        this.loading.set(false);
      },
      error: error => {
        this.error.set(this.readError(error));
        this.loading.set(false);
      }
    });
  }

  registerCustomer(): void {
    if (this.customerForm.invalid) {
      this.customerForm.markAllAsTouched();
      return;
    }

    this.run(
      this.api.registerCustomer(this.customerForm.getRawValue()),
      () => {
        this.customerForm.reset();
        this.refresh();
      },
      'Customer registered.'
    );
  }

  openAccount(): void {
    if (this.accountForm.invalid) {
      this.accountForm.markAllAsTouched();
      return;
    }

    const form = this.accountForm.getRawValue();
    this.run(
      this.api.openAccount(form.customerId, form.currencyCode.toUpperCase()),
      () => this.refresh(),
      'Account opened.'
    );
  }

  postDeposit(): void {
    if (this.depositForm.invalid) {
      this.depositForm.markAllAsTouched();
      return;
    }

    const form = this.depositForm.getRawValue();
    const account = this.accounts().find(item => item.id === form.accountId);
    if (!account) {
      this.error.set('Select a valid account.');
      return;
    }

    const signature = `${form.accountId}\u0000${form.amount}\u0000${account.currencyCode}`;
    if (signature !== this.depositRequestSignature) {
      this.depositRequestSignature = signature;
      this.depositKey = crypto.randomUUID();
    }

    const idempotencyKey = this.depositKey ?? crypto.randomUUID();
    this.depositKey = idempotencyKey;
    this.run(
      this.api.deposit(form.accountId, form.amount, account.currencyCode, idempotencyKey),
      () => {
        this.depositKey = null;
        this.depositRequestSignature = '';
        this.depositForm.controls.amount.setValue(0);
        this.refresh();
      },
      'Deposit posted.'
    );
  }

  postWithdrawal(): void {
    if (this.withdrawalForm.invalid) {
      this.withdrawalForm.markAllAsTouched();
      return;
    }

    const form = this.withdrawalForm.getRawValue();
    const account = this.accounts().find(item => item.id === form.accountId);
    if (!account) {
      this.error.set('Select a valid account.');
      return;
    }

    const signature = `${form.accountId}\u0000${form.amount}\u0000${account.currencyCode}`;
    if (signature !== this.withdrawalRequestSignature) {
      this.withdrawalRequestSignature = signature;
      this.withdrawalKey = crypto.randomUUID();
    }

    const idempotencyKey = this.withdrawalKey ?? crypto.randomUUID();
    this.withdrawalKey = idempotencyKey;
    this.run(
      this.api.withdraw(form.accountId, form.amount, account.currencyCode, idempotencyKey),
      () => {
        this.withdrawalKey = null;
        this.withdrawalRequestSignature = '';
        this.withdrawalForm.controls.amount.setValue(0);
        this.refresh();
      },
      'Withdrawal posted.'
    );
  }

  postTransfer(): void {
    if (this.transferForm.invalid) {
      this.transferForm.markAllAsTouched();
      return;
    }

    const form = this.transferForm.getRawValue();
    const source = this.accounts().find(item => item.id === form.sourceAccountId);
    if (!source) {
      this.error.set('Select a valid source account.');
      return;
    }

    if (form.sourceAccountId === form.destinationAccountId) {
      this.error.set('Source and destination accounts must be different.');
      return;
    }

    const signature = `${form.sourceAccountId}\u0000${form.destinationAccountId}\u0000${form.amount}\u0000${source.currencyCode}`;
    if (signature !== this.transferRequestSignature) {
      this.transferRequestSignature = signature;
      this.transferKey = crypto.randomUUID();
    }

    const idempotencyKey = this.transferKey ?? crypto.randomUUID();
    this.transferKey = idempotencyKey;
    this.run(
      this.api.transfer(
        form.sourceAccountId,
        form.destinationAccountId,
        form.amount,
        source.currencyCode,
        idempotencyKey
      ),
      () => {
        this.transferKey = null;
        this.transferRequestSignature = '';
        this.transferForm.controls.amount.setValue(0);
        this.refresh();
      },
      'Transfer posted.'
    );
  }

  addKycDocument(): void {
    if (this.kycForm.invalid) {
      this.kycForm.markAllAsTouched();
      return;
    }

    const customerId = this.selectedKycCustomer();
    if (!customerId) {
      this.error.set('Select a customer before adding KYC metadata.');
      return;
    }

    const form = this.kycForm.getRawValue();
    this.run(
      this.api.addKycDocument(customerId, {
        documentType: form.documentType,
        referenceCode: form.referenceCode,
        issuedOn: form.issuedOn || null,
        expiresOn: form.expiresOn || null
      }),
      () => {
        this.kycForm.reset({ documentType: 'Passport', referenceCode: 'SYNTH-', issuedOn: '', expiresOn: '' });
        this.loadKycDocuments(customerId);
      },
      'Synthetic KYC metadata recorded.'
    );
  }

  selectKycCustomer(customerId: string): void {
    this.selectedKycCustomer.set(customerId);
    this.loadKycDocuments(customerId);
  }

  reviewKycDocument(documentId: string, verified: boolean): void {
    this.run(
      this.api.reviewKycDocument(documentId, verified),
      () => this.loadKycDocuments(this.selectedKycCustomer()),
      verified ? 'KYC metadata verified.' : 'KYC metadata rejected.'
    );
  }

  closeAccount(account: BankAccount): void {
    if (account.balance !== 0 || account.status === 'Closed') {
      return;
    }

    if (!window.confirm(`Close zero-balance account ${account.accountNumber}?`)) {
      return;
    }

    this.run(this.api.closeAccount(account.id), () => this.refresh(), 'Account closed.');
  }

  reverseTransaction(): void {
    if (this.reversalForm.invalid) {
      this.reversalForm.markAllAsTouched();
      return;
    }

    const form = this.reversalForm.getRawValue();
    const signature = `${form.transactionId}\u0000${form.reason}`;
    if (signature !== this.reversalRequestSignature) {
      this.reversalRequestSignature = signature;
      this.reversalKey = crypto.randomUUID();
    }

    const idempotencyKey = this.reversalKey ?? crypto.randomUUID();
    this.reversalKey = idempotencyKey;
    this.run(
      this.api.reverseTransaction(form.transactionId, form.reason, idempotencyKey),
      () => {
        this.reversalKey = null;
        this.reversalRequestSignature = '';
        this.reversalForm.reset({ transactionId: '', reason: '' });
        this.refresh();
      },
      'Transaction reversal posted.'
    );
  }

  selectStatement(accountId: string): void {
    this.selectedStatementAccount.set(accountId);
    this.loadStatement(accountId);
  }

  signOut(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }

  accountNumber(accountId: string | undefined): string {
    return this.accounts().find(account => account.id === accountId)?.accountNumber ?? '—';
  }

  customerName(customerId: string): string {
    return this.customers().find(customer => customer.id === customerId)?.fullName ?? '—';
  }

  openAccountCount(): number {
    return this.accounts().filter(account => account.status !== 'Closed').length;
  }

  availableAccounts(): BankAccount[] {
    return this.accounts().filter(account => account.status === 'Active');
  }

  eligibleTransactions(): BankingTransaction[] {
    return this.transactions().filter(transaction =>
      transaction.status === 'Posted' &&
      transaction.type !== 'Reversal' &&
      !transaction.reversedByTransactionId
    );
  }

  private loadKycDocuments(customerId: string): void {
    this.api.kycDocuments(customerId).subscribe({
      next: documents => this.kycDocuments.set(documents),
      error: error => this.error.set(this.readError(error))
    });
  }

  private loadStatement(accountId: string): void {
    this.api.statement(accountId).subscribe({
      next: statement => this.statement.set(statement),
      error: error => this.error.set(this.readError(error))
    });
  }

  private run<T>(request: import('rxjs').Observable<T>, onSuccess: (value: T) => void, message: string): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    request.subscribe({
      next: value => {
        onSuccess(value);
        this.notice.set(message);
        this.busy.set(false);
      },
      error: error => {
        this.error.set(this.readError(error));
        this.busy.set(false);
      }
    });
  }

  private readError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as ProblemDetails;
      if (problem.detail) {
        return problem.detail;
      }

      if (problem.errors) {
        return Object.values(problem.errors).flat().join(' ');
      }

      return problem.title ?? 'The request failed. Please try again.';
    }

    return 'The request failed. Please try again.';
  }
}
