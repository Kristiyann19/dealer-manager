import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';
import { AdminPanelComponent } from './admin-panel.component';
import en from '../../../assets/i18n/en.json';

const dealer = {
  id: 2,
  name: 'Test Auto',
  isActive: true,
  userCount: 1,
  createdAt: '2026-12-03T10:00:00Z',
};
describe('Administration panel', () => {
  let http: HttpTestingController;
  function setup(section = 'dealerships', query: Record<string, string> = {}) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: {
            data: of({ section }),
            paramMap: of(convertToParamMap({ id: '2' })),
            queryParamMap: of(convertToParamMap(query)),
          },
        },
      ],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('en', en);
    translate.use('en').subscribe();
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AdminPanelComponent);
    fixture.detectChanges();
    return fixture;
  }
  afterEach(() => http?.verify());
  it('loads the selected access filter and keeps pagination separate from the table', () => {
    const fixture = setup('dealerships', { active: 'false' });
    const request = http.expectOne((r) => r.url === '/api/admin/dealerships');
    expect(request.request.params.get('isActive')).toBe('false');
    request.flush({ items: [{ ...dealer, isActive: false }], totalCount: 1 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Test Auto');
    expect(fixture.nativeElement.querySelector('table app-pagination')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-pagination')).not.toBeNull();
  });
  it('requires a reason, prevents duplicate submission and refreshes the list after saving', () => {
    const fixture = setup();
    const page = fixture.componentInstance;
    http
      .expectOne((r) => r.url === '/api/admin/dealerships')
      .flush({ items: [dealer], totalCount: 1 });
    page.changeDealership(dealer);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('button[type="submit"]').disabled).toBe(true);
    page.form.controls.reason.setValue('   ');
    page.save();
    http.expectNone((r) => r.method === 'PATCH');
    page.form.controls.reason.setValue('  Access review  ');
    page.save();
    page.save();
    const change = http.expectOne('/api/admin/dealerships/2/access');
    expect(change.request.body).toEqual({
      isActive: false,
      expectedIsActive: true,
      reason: 'Access review',
    });
    expect(page.busy()).toBe(true);
    change.flush(null);
    expect(page.target()).toBeNull();
    expect(page.loading()).toBe(true);
    http
      .expectOne((r) => r.url === '/api/admin/dealerships')
      .flush({ items: [{ ...dealer, isActive: false }], totalCount: 1 });
    fixture.detectChanges();
    expect(page.loading()).toBe(false);
    expect(page.data()?.dealerships.items[0].isActive).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Access updated successfully.');
  });
  it('retains the dialog and refreshes server state on a concurrent access change', () => {
    const fixture = setup();
    const page = fixture.componentInstance;
    http
      .expectOne((r) => r.url === '/api/admin/dealerships')
      .flush({ items: [dealer], totalCount: 1 });
    page.changeDealership(dealer);
    page.form.controls.reason.setValue('Review');
    page.save();
    http
      .expectOne('/api/admin/dealerships/2/access')
      .flush({ code: 'conflict' }, { status: 409, statusText: 'Conflict' });
    expect(page.saveError()).toBe('admin.errors.conflict');
    expect(page.busy()).toBe(false);
    expect(page.target()).not.toBeNull();
    http
      .expectOne((r) => r.url === '/api/admin/dealerships')
      .flush({ items: [{ ...dealer, isActive: false }], totalCount: 1 });
  });
  it('shows overview and recent audit using independent requests', () => {
    const fixture = setup('overview');
    http
      .expectOne('/api/admin/overview')
      .flush({
        dealerships: 3,
        activeDealerships: 2,
        suspendedDealerships: 1,
        users: 4,
        admins: 1,
      });
    const request = http.expectOne((r) => r.url === '/api/admin/audit');
    expect(request.request.params.get('limit')).toBe('5');
    request.flush({ items: [], totalCount: 0 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Active dealerships');
    expect(fixture.nativeElement.textContent).toContain('No administrative actions yet.');
  });
  it('offers no mutation for protected accounts', () => {
    const fixture = setup('users');
    http
      .expectOne((r) => r.url === '/api/admin/users')
      .flush({
        items: [
          {
            id: 1,
            email: 'admin@example.test',
            isActive: true,
            roles: ['Admin'],
            canManage: false,
            dealershipId: null,
            dealershipName: null,
            dealershipIsActive: null,
          },
        ],
        totalCount: 1,
      });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Protected account');
    expect(fixture.nativeElement.querySelector('tbody button')).toBeNull();
  });
});
