import { AuctionEstimateSummaryComponent } from '../components/auction-estimate-summary.component';
import { CANDIDATE_AUCTIONS_ENABLED } from '../../../configuration/features.config';
import { CandidateAuctionComponent } from '../components/candidate-auction.component';
import {
  LocalizedDatePipe,
  LocalizedNumberPipe,
  LocalizedCurrencyPipe,
} from '../../../shared/pipes/localized-format.pipe';
import { TranslatePipe } from '@ngx-translate/core';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';

import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PurchaseDialogComponent } from '../components/purchase-dialog.component';
import { PurchaseCandidateResult } from '../models/purchase.models';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  BehaviorSubject,
  catchError,
  distinctUntilChanged,
  finalize,
  map,
  of,
  switchMap,
} from 'rxjs';
import { CandidateApiService } from '../services/candidate-api.service';
import {
  CandidateDetails,
  CandidateEstimate,
  CandidateStatus,
  COST_CATEGORIES,
} from '../models/candidate.models';
import { CandidateStatusComponent } from '../components/candidate-status.component';
import { EstimateFormComponent } from '../components/estimate-form.component';
import { apiError, optionalText } from '../components/candidate-form-utils';
import { DialogModule } from 'primeng/dialog';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

@Component({
  selector: 'app-candidate-details',
  imports: [
    CandidateAuctionComponent,
    AuctionEstimateSummaryComponent,
    TranslatePipe,
    RouterLink,
    ReactiveFormsModule,
    LocalizedCurrencyPipe,
    LocalizedDatePipe,
    LocalizedNumberPipe,
    CandidateStatusComponent,
    EstimateFormComponent,
    PurchaseDialogComponent,
    DialogModule,
    ToastModule,
  ],
  templateUrl: './candidate-details.component.html',
  styleUrl: './candidate-details.component.css',
  providers: [MessageService],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CandidateDetailsComponent {
  protected readonly auctionsEnabled = inject(CANDIDATE_AUCTIONS_ENABLED);
  private readonly messages = inject(MessageService);
  private readonly api = inject(CandidateApiService);
  private readonly router = inject(Router);
  protected readonly showPurchase = signal(false);
  protected purchaseSaved(result: PurchaseCandidateResult) {
    this.showPurchase.set(false);
    this.router.navigate(['/vehicles', result.vehicleId], { state: { purchased: true } });
  }
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reload = new BehaviorSubject<void>(undefined);
  protected readonly candidate = signal<CandidateDetails | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly actionError = signal('');
  protected readonly notice = signal('');
  protected readonly savedVersion = signal(0);
  protected readonly busy = signal(false);
  protected readonly showEstimate = signal(false);
  protected readonly showAllVehicleData = signal(false);
  protected readonly decision = signal<'approve' | 'reject' | null>(null);
  protected readonly reason = new FormControl('', { nonNullable: true });
  protected readonly selectedVersion = signal<number | null>(null);
  protected readonly selectedEstimate = computed(() => {
    const candidate = this.candidate();
    return (
      candidate?.estimateHistory.find((estimate) => estimate.id === this.selectedVersion()) ??
      candidate?.latestEstimate ??
      null
    );
  });
  protected readonly scenarioBid = computed(
    () =>
      this.candidate()?.latestEstimate?.items.find((i) => i.category === 0)?.estimatedAmount ??
      null,
  );
  protected readonly statuses = CandidateStatus;
  protected readonly categories = COST_CATEGORIES;
  protected readonly canEvaluate = computed(() => {
    const status = this.candidate()?.status;
    return status === CandidateStatus.UnderReview || status === CandidateStatus.Approved;
  });
  protected readonly canEditEstimate = computed(
    () => this.canEvaluate() && (this.auctionsEnabled || this.candidate()?.acquisitionType !== 1),
  );

  constructor() {
    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        distinctUntilChanged(),
        switchMap((id) => {
          this.showAllVehicleData.set(false);
          this.showEstimate.set(false);
          this.showPurchase.set(false);
          this.decision.set(null);
          this.selectedVersion.set(null);
          this.notice.set('');
          this.actionError.set('');
          return this.reload.pipe(
            switchMap(() => {
              this.loading.set(true);
              this.error.set('');
              this.candidate.set(null);
              if (!Number.isInteger(id) || id < 1 || id > 2147483647)
                return of({ data: null, error: 'errors.invalidId' });
              return this.api.details(id).pipe(
                map((data) => ({ data, error: '' })),
                catchError((error) => of({ data: null, error: apiError(error) })),
              );
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.candidate.set(result.data);
        this.error.set(result.error);
        this.loading.set(false);
      });
  }
  protected refreshCandidate(clearActionError = true) {
    if (clearActionError) this.actionError.set('');
    this.decision.set(null);
    this.showEstimate.set(false);
    this.reload.next();
  }
  protected openEstimate() {
    if (!this.canEditEstimate()) return;
    this.decision.set(null);
    this.actionError.set('');
    this.notice.set('');
    this.showEstimate.set(true);
  }
  protected auctionSaved() {
    this.messages.clear();
    this.messages.add({ severity: 'success', detail: 'auction.saved', life: 5000 });
    this.refreshCandidate();
  }
  protected estimateSaved(estimate: CandidateEstimate) {
    this.selectedVersion.set(estimate.id);
    this.savedVersion.set(estimate.version);
    this.notice.set('');
    this.messages.clear();
    this.messages.add({
      severity: 'success',
      detail: 'candidate.versionSaved',
      data: { version: estimate.version },
      life: 5000,
    });
    this.refreshCandidate();
  }
  protected openDecision(decision: 'approve' | 'reject') {
    this.actionError.set('');
    this.notice.set('');
    this.reason.setValue('');
    this.decision.set(decision);
  }
  protected confirmDecision() {
    const candidate = this.candidate();
    const decision = this.decision();
    if (!candidate || !decision || this.busy() || !this.canEvaluate()) return;
    this.busy.set(true);
    this.actionError.set('');
    const request =
      decision === 'approve'
        ? this.api.approve(candidate.id)
        : this.api.reject(candidate.id, optionalText(this.reason.value));
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: () => {
          // Ignore a response if navigation has already moved to a different candidate.
          if (this.candidate()?.id !== candidate.id) return;
          this.decision.set(null);
          this.notice.set(decision === 'approve' ? 'candidate.approved' : 'candidate.rejected');
          this.messages.clear();
          this.messages.add({ severity: 'success', detail: this.notice(), life: 5000 });
          this.refreshCandidate();
        },
        error: (error) => {
          if (this.candidate()?.id === candidate.id) this.actionError.set(apiError(error, true));
        },
      });
  }

  protected closeDecision() {
    if (this.busy()) return;

    this.decision.set(null);
    this.reason.setValue('');
    if (this.actionError()) this.refreshCandidate(false);
  }
}
