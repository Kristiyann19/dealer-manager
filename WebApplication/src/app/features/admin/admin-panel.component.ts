import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  Subject,
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  finalize,
  forkJoin,
  map,
  of,
  switchMap,
} from 'rxjs';
import { TranslatePipe } from '@ngx-translate/core';
import { DialogModule } from 'primeng/dialog';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { AuthService } from '../../core/services/auth.service';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { LocalizedDatePipe, LocalizedNumberPipe } from '../../shared/pipes/localized-format.pipe';
import {
  AdminApiService,
  AdminDealership,
  AdminUser,
  AdminOverview,
  AdminPage,
  AdminAudit,
  AdminDetails,
} from './admin-api.service';

type Section = 'overview' | 'dealerships' | 'details' | 'users' | 'audit';
interface AccessTarget {
  kind: 'dealerships' | 'users';
  id: number;
  label: string;
  isActive: boolean;
}
interface PanelData {
  overview: AdminOverview | null;
  dealerships: AdminPage<AdminDealership>;
  users: AdminPage<AdminUser>;
  audit: AdminPage<AdminAudit>;
  details: AdminDetails | null;
}

@Component({
  imports: [
    RouterLink,
    ReactiveFormsModule,
    TranslatePipe,
    DialogModule,
    ToastModule,
    PaginationComponent,
    LocalizedDatePipe,
    LocalizedNumberPipe,
  ],
  providers: [MessageService],
  templateUrl: './admin-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminPanelComponent {
  private readonly api = inject(AdminApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroy = inject(DestroyRef);
  private readonly messages = inject(MessageService);
  readonly auth = inject(AuthService);
  readonly section = signal<Section>('overview');
  private readonly dealershipId = signal<number | null>(null);
  readonly search = new FormControl('', { nonNullable: true });
  readonly activeFilter = new FormControl<boolean | null>(null);
  private readonly query = signal('');
  readonly offset = signal(0);
  readonly limit = 15;
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly saveError = signal('');
  readonly target = signal<AccessTarget | null>(null);
  readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.maxLength(500), Validators.pattern(/\S/)]],
  });
  private readonly reload = new Subject<void>();
  readonly data = signal<PanelData | null>(null);
  // Typed defaults let every view share the same loading/refresh path.
  private emptyData(): PanelData {
    return {
      overview: null,
      dealerships: { items: [], totalCount: 0 },
      users: { items: [], totalCount: 0 },
      audit: { items: [], totalCount: 0 },
      details: null,
    };
  }
  constructor() {
    this.reload
      .pipe(
        switchMap(() => {
          this.loading.set(true);
          this.error.set('');
          this.data.set(null);
          const query = {
            search: this.query(),
            offset: this.offset(),
            limit: this.limit,
            isActive: this.activeFilter.value,
          };
          const empty = this.emptyData();
          const section = this.section();
          const id = this.dealershipId();
          return forkJoin({
            overview: section === 'overview' ? this.api.overview() : of(null),
            dealerships:
              section === 'dealerships' ? this.api.dealerships(query) : of(empty.dealerships),
            users: section === 'users' ? this.api.users(query) : of(empty.users),
            audit:
              section === 'audit' || section === 'overview'
                ? this.api.audit(section === 'overview' ? { ...query, limit: 5 } : query)
                : of(empty.audit),
            details: section === 'details' && id ? this.api.details(id, query) : of(null),
          }).pipe(
            map((data) => ({ data, error: '' })),
            catchError((error) => of({ data: null, error: this.errorKey(error) })),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.data.set(result.data);
        this.error.set(result.error);
        this.loading.set(false);
      });
    combineLatest([this.route.data, this.route.paramMap, this.route.queryParamMap])
      .pipe(takeUntilDestroyed())
      .subscribe(([data, params, query]) => {
        this.activeFilter.setValue(
          query.get('active') === 'true' ? true : query.get('active') === 'false' ? false : null,
          { emitEvent: false },
        );
        this.section.set(data['section'] as Section);
        this.dealershipId.set(Number(params.get('id')) || null);
        this.offset.set(0);
        this.refresh();
      });
    this.search.valueChanges
      .pipe(
        map((v) => v.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((value) => {
        this.query.set(value);
        this.offset.set(0);
        this.refresh();
      });
    this.activeFilter.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.offset.set(0);
      this.refresh();
    });
  }
  refresh() {
    this.reload.next();
  }
  titleKey() {
    return this.section() === 'details' ? 'admin.dealershipDetails' : `admin.${this.section()}`;
  }
  page(page: number) {
    this.offset.set((page - 1) * this.limit);
    this.refresh();
  }
  total() {
    const data = this.data();
    return this.section() === 'dealerships'
      ? (data?.dealerships.totalCount ?? 0)
      : this.section() === 'details'
        ? (data?.details?.users.totalCount ?? 0)
        : this.section() === 'users'
          ? (data?.users.totalCount ?? 0)
          : (data?.audit.totalCount ?? 0);
  }
  end() {
    return Math.min(this.offset() + this.limit, this.total());
  }
  changeDealership(item: AdminDealership) {
    this.open({ kind: 'dealerships', id: item.id, label: item.name, isActive: item.isActive });
  }
  changeUser(item: AdminUser) {
    if (item.canManage)
      this.open({ kind: 'users', id: item.id, label: item.email, isActive: item.isActive });
  }
  private open(target: AccessTarget) {
    if (this.busy()) return;
    this.form.reset();
    this.saveError.set('');
    this.target.set(target);
  }
  close() {
    if (!this.busy()) this.target.set(null);
  }
  save() {
    const target = this.target();
    if (!target || this.busy() || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.saveError.set('');
    this.api
      .access(target.kind, target.id, {
        isActive: !target.isActive,
        expectedIsActive: target.isActive,
        reason: this.form.getRawValue().reason.trim(),
      })
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe({
        next: () => {
          this.target.set(null);
          this.messages.add({ severity: 'success', detail: 'admin.saved', life: 5000 });
          this.refresh();
        },
        error: (error) => {
          const key = this.errorKey(error);
          this.saveError.set(key);
          if (error.status === 409) this.refresh();
        },
      });
  }
  private errorKey(error: HttpErrorResponse) {
    if (error.status === 403) return 'auth.errors.forbidden';
    if (error.status === 404) return 'admin.errors.notFound';
    if (error.status === 409)
      return error.error?.code === 'protectedAccount'
        ? 'admin.errors.protectedAccount'
        : 'admin.errors.conflict';
    if (error.status === 400) return 'admin.errors.validation';
    return 'admin.errors.unavailable';
  }
}
