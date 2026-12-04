import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { CandidateCreateComponent } from './pages/candidate-create.component';
import { CANDIDATE_AUCTIONS_ENABLED } from '../../configuration/features.config';
import { CandidateDetailsComponent } from './pages/candidate-details.component';
import { CandidateListComponent } from './pages/candidate-list.component';
import { EstimateFormComponent } from './components/estimate-form.component';
import {
  CandidateDetails,
  CandidateEstimate,
  CandidateStatus,
  CostCategory,
} from './models/candidate.models';
import { apiError } from './components/candidate-form-utils';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import en from '../../../assets/i18n/en.json';
import bg from '../../../assets/i18n/bg.json';
import { registerLocaleData } from '@angular/common';
import bgLocale from '@angular/common/locales/bg';

registerLocaleData(bgLocale);

const estimate: CandidateEstimate = {
  id: 7,
  candidateId: 12,
  version: 1,
  expectedSellingPrice: 7000,
  notes: 'Original estimate',
  createdAt: '2026-09-23T10:00:00Z',
  isDecisionSnapshot: false,
  items: [
    { id: 9, category: CostCategory.Purchase, description: 'Purchase', estimatedAmount: 3000 },
  ],
  financialAnalysis: { estimatedTotalCost: 3000, expectedProfit: 4000, expectedRoi: 133.33 },
};
const candidate: CandidateDetails = {
  vehicleId: null,
  id: 12,
  make: 'BMW',
  model: '320d',
  year: null,
  mileage: 0,
  status: CandidateStatus.UnderReview,
  askingPrice: 3000,
  expectedSellingPrice: null,
  createdAt: '2026-09-23T10:00:00Z',
  estimatedTotalCost: null,
  expectedProfit: null,
  expectedRoi: null,
  vin: null,
  source: null,
  location: null,
  notes: null,
  rejectedAt: null,
  purchasedAt: null,
  estimateHistory: [],
  latestEstimate: null,
};
function input(fixture: ComponentFixture<unknown>, selector: string, value: string) {
  const element: HTMLInputElement = fixture.nativeElement.querySelector(selector);
  element.value = value;
  element.dispatchEvent(new Event('input'));
  fixture.detectChanges();
}
function button(fixture: ComponentFixture<unknown>, text: string): HTMLButtonElement {
  return Array.from(
    fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
  ).find(
    (element) =>
      element.getAttribute('aria-label') === text || element.textContent?.trim() === text,
  )!;
}
function submit(fixture: ComponentFixture<unknown>) {
  fixture.nativeElement
    .querySelector('form')
    .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
  fixture.detectChanges();
}

describe('Candidate module HTTP workflows', () => {
  let http: HttpTestingController;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  beforeEach(() => {
    params = new BehaviorSubject(convertToParamMap({ id: '12' }));
    TestBed.configureTestingModule({
      providers: [
        // Keep exercising the retained auction workflows behind the disabled rollout flag.
        { provide: CANDIDATE_AUCTIONS_ENABLED, useValue: true },
        provideTranslateService(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { paramMap: params } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('en', en);
    translate.setTranslation('bg', bg);
    translate.use('en').subscribe();
  });
  afterEach(() => http.verify());

  it('switches acquisition methods, validates auction fields and sends no asking price for an auction', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.detectChanges();
    input(fixture, '#make', 'BMW');
    input(fixture, '#model', '320d');
    const select: HTMLSelectElement = fixture.nativeElement.querySelector('#acquisition-type');
    select.selectedIndex = 1;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#asking-price')).toBeNull();
    submit(fixture);
    http.expectNone('/api/candidates');
    input(fixture, '#auction-platform', ' BCA ');
    input(fixture, '#auction-lotNumber', '123');
    input(fixture, '#auction-maxBid', '0');
    submit(fixture);
    http.expectNone('/api/candidates');
    input(fixture, '#auction-maxBid', '7500');
    input(fixture, '#auction-listingUrl', 'javascript:alert(1)');
    submit(fixture);
    http.expectNone('/api/candidates');
    input(fixture, '#auction-listingUrl', 'https://example.test/lot/123');
    submit(fixture);
    submit(fixture); // One request while saving.
    const request = http.expectOne('/api/candidates');
    expect(request.request.body.acquisitionType).toBe(1);
    expect(request.request.body.askingPrice).toBeNull();
    expect(request.request.body.auctionDetails).toMatchObject({
      platform: 'BCA',
      lotNumber: '123',
      maxBid: 7500,
      observedBid: null,
    });
    request.flush({ ...candidate, acquisitionType: 1 });
    expect(router.navigate).toHaveBeenCalledWith(['/candidates', 12]);
  });

  it('restores direct-price validation when switching back from an auction', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture.detectChanges();
    input(fixture, '#make', 'BMW');
    input(fixture, '#model', '320d');
    const select: HTMLSelectElement = fixture.nativeElement.querySelector('#acquisition-type');
    select.selectedIndex = 1;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    input(fixture, '#auction-platform', 'BCA');
    select.selectedIndex = 0;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#auction-platform')).toBeNull();
    submit(fixture);
    http.expectNone('/api/candidates');
    input(fixture, '#asking-price', '4000');
    submit(fixture);
    const request = http.expectOne('/api/candidates');
    expect(request.request.body).toMatchObject({
      acquisitionType: 0,
      askingPrice: 4000,
      auctionDetails: null,
    });
    request.flush(candidate);
  });

  it('edits auction data, refetches details and prevents purchasing an approved auction', () => {
    const auction = {
      platform: 'BCA',
      lotNumber: '123',
      listingUrl: null,
      country: 'DE',
      endsAt: null,
      observedBid: 8000,
      maxBid: 7500,
    };
    const data = {
      ...candidate,
      status: CandidateStatus.Approved,
      acquisitionType: 1,
      askingPrice: null,
      auctionDetails: auction,
    };
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    http.expectOne('/api/candidates/12').flush(data);
    fixture.detectChanges();
    expect(button(fixture, en.purchase.action)).toBeUndefined();
    expect(fixture.nativeElement.textContent).toContain(en.auction.overLimit);
    button(fixture, en.auction.edit).click();
    fixture.detectChanges();
    input(fixture, '#auction-maxBid', '8500');
    submit(fixture);
    const request = http.expectOne('/api/candidates/12/auction-details');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body.maxBid).toBe(8500);
    request.flush({ ...data, auctionDetails: { ...auction, maxBid: 8500 } });
    const reload = http.expectOne('/api/candidates/12');
    reload.flush({ ...data, auctionDetails: { ...auction, maxBid: 8500 } });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.auction.saved);
    expect(fixture.nativeElement.textContent).not.toContain(en.auction.overLimit);
  });

  it('previews auction terms on the server, cancels stale calculations and saves only valid current inputs', async () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', {
      ...candidate,
      acquisitionType: 1,
      askingPrice: null,
    });
    fixture.detectChanges();
    input(fixture, '#estimate-price', '12000');
    input(fixture, '#amount-0', '8000');
    input(fixture, '#auction-calc-targetProfit', '2000');
    input(fixture, '#auction-calc-feeValue', '500');
    input(fixture, '#auction-calc-contingency', '200');
    const save = button(fixture, en.candidate.editor.save);
    expect(save.disabled).toBe(true);
    await new Promise((resolve) => setTimeout(resolve, 400));
    const stale = http.expectOne('/api/candidates/auction-calculation');
    input(fixture, '#auction-calc-contingency', '300');
    expect(stale.cancelled).toBe(true);
    await new Promise((resolve) => setTimeout(resolve, 400));
    const preview = http.expectOne('/api/candidates/auction-calculation');
    expect(preview.request.body.auctionTerms).toEqual({
      targetProfit: 2000,
      feeType: 0,
      feeValue: 500,
      minimumFee: 0,
      contingency: 300,
    });
    const result = {
      financialAnalysis: { estimatedTotalCost: 8800, expectedProfit: 3200, expectedRoi: 36.36 },
      calculatedFee: 500,
      recommendedMaxBid: 9200,
      personalMaxBid: 9500,
      profitAtPersonalMaxBid: 1700,
      personalLimitExceedsRecommended: true,
      scenarioBelowTarget: false,
    };
    preview.flush(result);
    fixture.detectChanges();
    expect(save.disabled).toBe(false);
    expect(fixture.nativeElement.textContent).toContain(en.auctionCalculator.limitWarning);
    expect(fixture.nativeElement.textContent).toContain('€9,200.00');
    input(fixture, '#auction-calc-feeValue', '-1');
    expect(save.disabled).toBe(true);
    expect(fixture.nativeElement.textContent).not.toContain('€9,200.00');
    submit(fixture);
    http.expectNone('/api/candidates/estimates');
    input(fixture, '#auction-calc-feeValue', '500');
    await new Promise((resolve) => setTimeout(resolve, 400));
    http.expectOne('/api/candidates/auction-calculation').flush(result);
    fixture.detectChanges();
    submit(fixture);
    submit(fixture);
    const saveRequest = http.expectOne('/api/candidates/estimates');
    expect(saveRequest.request.body.auctionTerms).toEqual(preview.request.body.auctionTerms);
    expect(saveRequest.request.body.auctionTerms).not.toHaveProperty('personalMaxBid');
    saveRequest.flush(estimate);
  });

  it('copies legacy auction fee rows into fixed terms without double counting', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', {
      ...candidate,
      acquisitionType: 1,
      askingPrice: null,
      latestEstimate: {
        ...estimate,
        items: [
          ...estimate.items,
          { id: 10, category: CostCategory.AuctionFee, description: '', estimatedAmount: 300 },
          { id: 11, category: CostCategory.AuctionFee, description: '', estimatedAmount: 200 },
          { id: 12, category: CostCategory.Transport, description: '', estimatedAmount: 700 },
        ],
      },
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#auction-calc-feeValue').value).toBe('500');
    expect(
      fixture.nativeElement.querySelectorAll('input[formControlName="estimatedAmount"]').length,
    ).toBe(2);
    const options = Array.from(
      fixture.nativeElement.querySelectorAll('#category-1 option') as NodeListOf<HTMLOptionElement>,
    );
    expect(options.some((option) => option.textContent === en.cost['9'])).toBe(false);
    http.expectNone('/api/candidates/auction-calculation'); // Target profit is still missing.
  });

  it('shows preview failures, supports retry and validates percentage settings', async () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', {
      ...candidate,
      acquisitionType: 1,
      latestEstimate: {
        ...estimate,
        auctionTerms: {
          targetProfit: 1000,
          feeType: 1,
          feeValue: 5,
          minimumFee: 100,
          contingency: 200,
          personalMaxBid: 4000,
        },
      },
    });
    fixture.detectChanges();
    input(fixture, '#auction-calc-feeValue', '101');
    await new Promise((resolve) => setTimeout(resolve, 400));
    http.expectNone('/api/candidates/auction-calculation');
    input(fixture, '#auction-calc-feeValue', '5');
    await new Promise((resolve) => setTimeout(resolve, 400));
    http
      .expectOne('/api/candidates/auction-calculation')
      .flush({}, { status: 503, statusText: 'Unavailable' });
    fixture.detectChanges();
    expect(button(fixture, en.candidate.editor.save).disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain(en.errors.unavailable);
    button(fixture, en.ui.try_again).click();
    await new Promise((resolve) => setTimeout(resolve, 400));
    http.expectOne('/api/candidates/auction-calculation').flush({
      financialAnalysis: estimate.financialAnalysis,
      calculatedFee: 150,
      recommendedMaxBid: 5400,
      personalMaxBid: null,
      profitAtPersonalMaxBid: null,
      personalLimitExceedsRecommended: false,
      scenarioBelowTarget: false,
    });
    fixture.detectChanges();
    expect(button(fixture, en.candidate.editor.save).disabled).toBe(false);
    const feeType: HTMLSelectElement = fixture.nativeElement.querySelector('#auction-calc-feeType');
    feeType.selectedIndex = 0;
    feeType.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#auction-calc-minimumFee')).toBeNull();
    await new Promise((resolve) => setTimeout(resolve, 400));
    const request = http.expectOne('/api/candidates/auction-calculation');
    expect(request.request.body.auctionTerms.minimumFee).toBe(0);
    request.flush({
      financialAnalysis: estimate.financialAnalysis,
      calculatedFee: 5,
      recommendedMaxBid: 5795,
      personalMaxBid: null,
      profitAtPersonalMaxBid: null,
      personalLimitExceedsRecommended: false,
      scenarioBelowTarget: false,
    });
  });

  it('starts an auction estimate from the latest scenario without treating the bid limit as a purchase', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', {
      ...candidate,
      acquisitionType: 1,
      askingPrice: null,
      latestEstimate: estimate,
      auctionDetails: {
        platform: 'BCA',
        lotNumber: '123',
        listingUrl: null,
        country: null,
        endsAt: null,
        observedBid: 8000,
        maxBid: 9000,
      },
    });
    fixture.detectChanges();
    const amounts = fixture.nativeElement.querySelectorAll(
      'input[formControlName="estimatedAmount"]',
    );
    expect(amounts[0].value).toBe('3000');
    expect(fixture.nativeElement.textContent).toContain(en.auction.scenarioHelp);
    expect(fixture.nativeElement.textContent).not.toContain(en.candidate.negotiatedPurchaseHelp);
  });

  it('filters candidates by acquisition type with server pagination', () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    http.expectOne((r) => r.url === '/api/candidates').flush({ items: [], totalCount: 0 });
    fixture.detectChanges();
    const select: HTMLSelectElement = fixture.nativeElement.querySelector('select');
    select.selectedIndex = 2;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    const request = http.expectOne((r) => r.url === '/api/candidates');
    expect(request.request.params.get('AcquisitionType')).toBe('1');
    expect(request.request.params.get('Offset')).toBe('0');
    request.flush({ items: [], totalCount: 0 });
  });

  it('shows one compact vehicle row and expands remaining candidate data without refetching', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    http.expectOne('/api/candidates/12').flush({
      ...candidate,
      vin: 'VIN123',
      source: 'Broker',
      location: 'Sofia',
      notes: 'Vehicle notes',
    });
    fixture.detectChanges();
    const section: HTMLElement = fixture.nativeElement.querySelector(
      'section[aria-label="' + en.ui.vehicle_details + '"]',
    );
    expect(section.querySelectorAll('dt').length).toBe(3);
    expect(section.querySelector('dl')!.classList.contains('grid-cols-3')).toBe(true);
    expect(section.textContent).not.toContain('Broker');
    const toggle = section.querySelector('button')!;
    toggle.click();
    fixture.detectChanges();
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(section.textContent).toContain('Broker');
    expect(section.textContent).toContain('Vehicle notes');
    expect(section.querySelectorAll('dt').length).toBe(5);
    toggle.click();
    fixture.detectChanges();
    expect(section.querySelectorAll('dt').length).toBe(3);
    expect(section.textContent).not.toContain('Vehicle notes');
  });

  it('does not submit an empty form or whitespace-only make', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    submit(fixture);
    expect(fixture.nativeElement.textContent).toContain('Make is required.');
    input(fixture, '#make', '   ');
    input(fixture, '#model', '320d');
    input(fixture, '#asking-price', '0');
    submit(fixture);
    http.expectNone('/api/candidates');
  });
  it('sends integer/nullable fields, preserves zero, prevents duplicate submissions and navigates to the saved candidate', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    input(fixture, '#make', ' BMW ');
    input(fixture, '#model', '320d');
    input(fixture, '#asking-price', '0');
    input(fixture, '#mileage', '0');
    submit(fixture);
    submit(fixture);
    const request = http.expectOne('/api/candidates');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      acquisitionType: 0,
      auctionDetails: null,
      make: 'BMW',
      model: '320d',
      year: null,
      mileage: 0,
      askingPrice: 0,
      vin: null,
      notes: null,
    });
    request.flush(candidate);
    expect(navigate).toHaveBeenCalledWith(['/candidates', 12]);
  });
  it('keeps the create draft and displays server validation errors', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    input(fixture, '#make', 'BMW');
    input(fixture, '#model', '320d');
    input(fixture, '#asking-price', '7000');
    submit(fixture);
    http
      .expectOne('/api/candidates')
      .flush(
        { errors: { Year: ['Year is out of range.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.errors.validation);
    expect(fixture.nativeElement.querySelector('#make').value).toBe('BMW');
    expect(button(fixture, 'Create candidate').disabled).toBe(false);
  });
  it('rejects fractional years and negative mileage before sending', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    input(fixture, '#make', 'BMW');
    input(fixture, '#model', '320d');
    input(fixture, '#asking-price', '7000');
    input(fixture, '#year', '2020.5');
    input(fixture, '#mileage', '-1');
    submit(fixture);
    http.expectNone('/api/candidates');
  });
  it('saves estimates with numeric categories and without editable versions or snapshot flags', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', { ...candidate, latestEstimate: estimate });
    fixture.detectChanges();
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    button(fixture, 'Replace draft items with latest estimate').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').disabled).toBe(false);
    submit(fixture);
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body).toEqual({
      candidateId: 12,
      expectedSellingPrice: 7000,
      notes: null,
      items: [{ category: 0, description: 'Purchase', estimatedAmount: 3000 }],
    });
    expect(estimate.items[0].estimatedAmount).toBe(3000);
    request.flush({ ...estimate, version: 2 });
    expect(saved).toHaveBeenCalledOnce();
  });
  it('keeps cost inputs visible and recalculates profit and sales margin', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', candidate);
    fixture.detectChanges();
    const editor = fixture.nativeElement.querySelector('#estimate-editor-0');
    expect(editor.hidden).toBe(false);
    input(fixture, '#estimate-price', '10000');
    input(fixture, '#amount-0', '7500');
    const summary = () => fixture.nativeElement.querySelector('dl').textContent;
    expect(summary()).toContain('25.00%');
    button(fixture, '+ Add cost item').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#estimate-editor-1').hidden).toBe(false);
    input(fixture, '#amount-1', '500');
    expect(summary()).toContain('20.00%');
    input(fixture, '#amount-1', '3500');
    expect(summary()).toContain('-10.00%');
    expect(fixture.nativeElement.querySelectorAll('dd.text-red-600').length).toBe(2);
    input(fixture, '#estimate-price', '0');
    expect(summary()).not.toContain('Infinity');
    expect(summary()).toContain('—');
  });
  it('requires at least one valid estimate item and permits a zero amount', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', candidate);
    fixture.detectChanges();
    submit(fixture);
    http.expectNone('/api/candidates/estimates');
    expect(button(fixture, 'Remove').disabled).toBe(true);
    button(fixture, '+ Add cost item').click();
    fixture.detectChanges();
    input(fixture, '#description-1', 'No charge');
    input(fixture, '#amount-1', '0');
    input(fixture, '#estimate-price', '7000');
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.items[0].estimatedAmount).toBe(3000);
    expect(request.request.body.items[1].estimatedAmount).toBe(0);
    request.flush(estimate);
  });
  it('enables save only for a valid estimate and accepts an empty description without a placeholder', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', candidate);
    fixture.detectChanges();
    const save = () =>
      fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement;
    expect(save().disabled).toBe(true);
    input(fixture, '#estimate-price', '7000');
    expect(save().disabled).toBe(false);
    button(fixture, '+ Add cost item').click();
    fixture.detectChanges();
    expect(save().disabled).toBe(true);
    const description: HTMLInputElement = fixture.nativeElement.querySelector('#description-1');
    description.dispatchEvent(new Event('focus'));
    description.dispatchEvent(new Event('blur'));
    fixture.detectChanges();
    expect(description.hasAttribute('placeholder')).toBe(false);
    expect(description.classList.contains('ng-invalid')).toBe(false);
    expect(fixture.nativeElement.textContent).not.toContain(en.ui.description_is_required);
    input(fixture, '#amount-1', '100');
    expect(save().disabled).toBe(false);
    input(fixture, '#amount-1', '');
    fixture.nativeElement.querySelector('#amount-1').dispatchEvent(new Event('blur'));
    fixture.detectChanges();
    expect(save().disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain(en.ui.enter_an_amount_of_zero_or_more);
    input(fixture, '#amount-1', '-1');
    expect(save().disabled).toBe(true);
    input(fixture, '#amount-1', '0');
    expect(save().disabled).toBe(false);
    save().click();
    fixture.detectChanges();
    expect(save().disabled).toBe(true);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.items[1]).toEqual({
      category: CostCategory.Other,
      description: '',
      estimatedAmount: 0,
    });
    request.flush(estimate);
  });
  it('preserves the editable negotiated purchase when copying other costs from history', () => {
    const historical: CandidateEstimate = {
      ...estimate,
      items: [
        { id: 10, category: CostCategory.Transport, description: 'Delivery', estimatedAmount: 500 },
        {
          id: 11,
          category: CostCategory.Purchase,
          description: 'Old offer',
          estimatedAmount: 3500,
        },
      ],
    };
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', { ...candidate, latestEstimate: historical });
    fixture.detectChanges();
    input(fixture, '#amount-0', '2700');
    button(fixture, 'Replace draft items with latest estimate').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').value).toBe('2700');
    expect(fixture.nativeElement.querySelector('#amount-0').disabled).toBe(false);
    expect(fixture.nativeElement.querySelector('#category-0').disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('#description-0').disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('[aria-label="Remove cost item 1"]').disabled).toBe(
      true,
    );
    expect(fixture.nativeElement.querySelector('#category-1').textContent).not.toContain(
      'Purchase',
    );
    input(fixture, '#amount-1', '650');
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.items).toEqual([
      { category: CostCategory.Purchase, description: 'Purchase', estimatedAmount: 2700 },
      { category: CostCategory.Transport, description: 'Delivery', estimatedAmount: 650 },
    ]);
    expect(historical.items[1].estimatedAmount).toBe(3500);
    request.flush(estimate);
  });
  it('submits a zero asking price without treating it as missing', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', { ...candidate, askingPrice: 0 });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').disabled).toBe(false);
    input(fixture, '#estimate-price', '7000');
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.items[0].estimatedAmount).toBe(0);
    request.flush(estimate);
  });
  it('allows a purchase estimate for legacy candidates without an asking price', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', { ...candidate, askingPrice: null });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').disabled).toBe(false);
    input(fixture, '#estimate-price', '7000');
    submit(fixture);
    http.expectNone('/api/candidates/estimates');
    input(fixture, '#amount-0', '3200');
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.items[0].estimatedAmount).toBe(3200);
    request.flush(estimate);
  });
  it('creates with the compact fields and optional VIN, without a selling price', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    const controls = Array.from(
      fixture.nativeElement.querySelectorAll('[formControlName]') as NodeListOf<Element>,
    ).map((element) => element.getAttribute('formControlName'));
    expect(controls.sort()).toEqual([
      'acquisitionType',
      'askingPrice',
      'make',
      'mileage',
      'model',
      'notes',
      'vin',
      'year',
    ]);
    expect(fixture.nativeElement.textContent).toContain(en.candidate.askingPriceRequired);
    expect(fixture.nativeElement.querySelector('#selling-price')).toBeNull();
  });
  it('prefills purchase cost from the offer while requiring an independent selling price', () => {
    const fixture = TestBed.createComponent(EstimateFormComponent);
    fixture.componentRef.setInput('candidate', candidate);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').value).toBe('3000');
    expect(fixture.nativeElement.querySelector('#estimate-price').value).toBe('');
    submit(fixture);
    http.expectNone('/api/candidates/estimates');
    input(fixture, '#estimate-price', '7000');
    submit(fixture);
    const request = http.expectOne('/api/candidates/estimates');
    expect(request.request.body.expectedSellingPrice).toBe(7000);
    expect(request.request.body.items).toEqual([
      { category: 0, description: 'Purchase', estimatedAmount: 3000 },
    ]);
    expect(request.request.body).not.toHaveProperty('askingPrice');
    request.flush(estimate);
  });
  it('shows both prices separately and a pending sale price before an estimate', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('€3,000.00');
    expect(fixture.nativeElement.textContent).toContain(en.candidate.sellingPricePending);
  });
  it('updates the candidate price only after successfully saving the first negotiated estimate', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    button(fixture, '+ New estimate').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').disabled).toBe(false);
    input(fixture, '#amount-0', '2500');
    input(fixture, '#estimate-price', '7000');
    button(fixture, '+ Add cost item').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[aria-label="Remove cost item 1"]').disabled).toBe(
      true,
    );
    fixture.nativeElement.querySelector('[aria-label="Remove cost item 2"]').click();
    fixture.detectChanges();
    submit(fixture);
    const failed = http.expectOne('/api/candidates/estimates');
    expect(failed.request.body.items[0].estimatedAmount).toBe(2500);
    failed.flush({}, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.financial-summary').textContent).toContain(
      '€3,000.00',
    );
    expect(fixture.nativeElement.querySelector('#amount-0').value).toBe('2500');
    http.expectNone('/api/candidates/12');
    submit(fixture);
    const saved = { ...estimate, items: [{ ...estimate.items[0], estimatedAmount: 2500 }] };
    http.expectOne('/api/candidates/estimates').flush(saved);
    http
      .expectOne('/api/candidates/12')
      .flush({ ...candidate, askingPrice: 2500, latestEstimate: saved, estimateHistory: [saved] });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.financial-summary').textContent).toContain(
      '€2,500.00',
    );
    expect(fixture.nativeElement.querySelector('#amount-0')).toBeNull();
  });
  it('cancels a negotiated draft without changing the candidate price or sending a request', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    button(fixture, '+ New estimate').click();
    fixture.detectChanges();
    input(fixture, '#amount-0', '2500');
    button(fixture, en.candidate.editor.cancel).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.financial-summary').textContent).toContain(
      '€3,000.00',
    );
    button(fixture, '+ New estimate').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#amount-0').value).toBe('3000');
    http.expectNone('/api/candidates/estimates');
  });
  it('requires an estimate before approval', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    expect(button(fixture, 'Approve candidate').disabled).toBe(true);
    expect(button(fixture, 'Refresh candidate')).toBeUndefined();
  });
  it('loads fresh list data on return after a candidate mutation', () => {
    const first = TestBed.createComponent(CandidateListComponent);
    first.detectChanges();
    http
      .expectOne((request) => request.url === '/api/candidates')
      .flush({ items: [candidate], totalCount: 1 });
    first.detectChanges();
    expect(button(first, 'Refresh list')).toBeUndefined();
    first.destroy();
    const returned = TestBed.createComponent(CandidateListComponent);
    returned.detectChanges();
    http
      .expectOne((request) => request.url === '/api/candidates')
      .flush({ items: [{ ...candidate, status: CandidateStatus.Purchased }], totalCount: 1 });
    returned.detectChanges();
    expect(returned.nativeElement.textContent).toContain('Purchased');
    expect(returned.nativeElement.textContent).not.toContain('Under Review');
  });
  it('re-fetches candidate details after approval and preserves the success message', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http
      .expectOne('/api/candidates/12')
      .flush({ ...candidate, latestEstimate: estimate, estimateHistory: [estimate] });
    fixture.detectChanges();
    button(fixture, 'Approve candidate').click();
    fixture.detectChanges();
    button(fixture, 'Confirm approval').click();
    fixture.detectChanges();
    const request = http.expectOne('/api/candidates/12/approve');
    expect(request.request.method).toBe('POST');
    request.flush({
      ...candidate,
      status: CandidateStatus.Approved,
      latestEstimate: estimate,
      estimateHistory: [estimate],
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.ui.loading_candidate);
    http.expectOne('/api/candidates/12').flush({
      ...candidate,
      status: CandidateStatus.Approved,
      latestEstimate: estimate,
      estimateHistory: [estimate],
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Candidate approved.');
    expect(button(fixture, 'Approve candidate')).toBeUndefined();
  });
  it('retains a rejected candidate and removes evaluation actions after saving the reason', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    button(fixture, 'Reject').click();
    fixture.detectChanges();
    input(fixture, '#rejection-reason', ' Too expensive ');
    button(fixture, 'Confirm rejection').click();
    const request = http.expectOne('/api/candidates/12/reject');
    expect(request.request.body).toEqual({ reason: 'Too expensive' });
    request.flush({
      ...candidate,
      status: CandidateStatus.Rejected,
      rejectedAt: candidate.createdAt,
      notes: 'Rejection reason: Too expensive',
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.ui.loading_candidate);
    http.expectOne('/api/candidates/12').flush({
      ...candidate,
      status: CandidateStatus.Rejected,
      rejectedAt: candidate.createdAt,
      notes: 'Rejection reason: Too expensive',
    });
    fixture.detectChanges();
    expect(button(fixture, '+ New estimate')).toBeUndefined();
    expect(button(fixture, 'Reject')).toBeUndefined();
    button(fixture, en.vehicle.dossier.more).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Too expensive');
  });
  it('shows a conflict instead of optimistically changing status', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush(candidate);
    fixture.detectChanges();
    button(fixture, 'Reject').click();
    fixture.detectChanges();
    button(fixture, 'Confirm rejection').click();
    http
      .expectOne('/api/candidates/12/reject')
      .flush({ detail: 'Candidate was purchased.' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.errors.conflict);
    expect(fixture.nativeElement.textContent).toContain('Under Review');
  });
  it('handles missing candidates and route ID changes', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    http.expectOne('/api/candidates/12').flush({}, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('could not be found');
    params.next(convertToParamMap({ id: '13' }));
    http.expectOne('/api/candidates/13').flush({ ...candidate, id: 13, model: 'X5' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('h1').textContent).toContain('BMW X5');
  });
  it('paginates on the server and distinguishes missing estimates from zero', () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    fixture.detectChanges();
    const request = http.expectOne((req) => req.url === '/api/candidates');
    expect(request.request.params.get('Limit')).toBe('15');
    expect(request.request.params.get('Offset')).toBe('0');
    request.flush({
      items: [
        candidate,
        { ...candidate, id: 13, estimatedTotalCost: 0, expectedProfit: 0, expectedRoi: 0 },
      ],
      totalCount: 16,
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No estimate');
    expect(fixture.nativeElement.textContent).toContain('€0.00');
    button(fixture, 'Next').click();
    const page = http.expectOne((req) => req.url === '/api/candidates');
    expect(page.request.params.get('Offset')).toBe('15');
    page.flush({ items: [{ ...candidate, id: 14 }], totalCount: 16 });
    fixture.detectChanges();
    expect(button(fixture, 'Next').disabled).toBe(true);
  });
  it('searches remotely after debounce and cancels an obsolete request', async () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    fixture.detectChanges();
    const original = http.expectOne((req) => req.url === '/api/candidates');
    input(fixture, 'input[type="search"]', 'BMW');
    await new Promise((resolve) => setTimeout(resolve, 400));
    expect(original.cancelled).toBe(true);
    const request = http.expectOne((req) => req.params.get('TextFilter') === 'BMW');
    expect(request.request.params.get('Offset')).toBe('0');
    request.flush({ items: [], totalCount: 0 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No matching candidates');
  });
  it('does not present failed loads as an empty list', () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    fixture.detectChanges();
    http
      .expectOne((req) => req.url === '/api/candidates')
      .flush({}, { status: 503, statusText: 'Unavailable' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Cannot reach the server');
    expect(fixture.nativeElement.textContent).not.toContain('No candidates yet');
  });
  it('warns about uncertain write outcomes rather than automatically retrying a POST', () => {
    expect(apiError(new HttpErrorResponse({ status: 0 }), true)).toBe('errors.uncertainWrite');
  });
  it('switches labels and existing validation errors without losing a candidate draft', () => {
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    input(fixture, '#model', '320d');
    submit(fixture);
    const translate = TestBed.inject(TranslateService);
    translate.use('bg').subscribe();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(bg.ui.make_is_required);
    expect(button(fixture, bg.candidate.create)).toBeDefined();
    expect(fixture.nativeElement.querySelector('#model').value).toBe('320d');
    translate.use('en').subscribe();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(en.ui.make_is_required);
    expect(fixture.nativeElement.querySelector('#model').value).toBe('320d');
    http.expectNone('/api/candidates');
  });
  it('translates a displayed API error when the language changes', () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    fixture.detectChanges();
    http
      .expectOne((req) => req.url === '/api/candidates')
      .flush({}, { status: 503, statusText: 'Unavailable' });
    TestBed.inject(TranslateService).use('bg').subscribe();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(bg.errors.unavailable);
  });
});

describe('Candidate UI with auctions hidden by default', () => {
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: new BehaviorSubject(convertToParamMap({ id: '12' })) },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('en', en);
    translate.use('en').subscribe();
  });
  afterEach(() => http.verify());

  it('creates direct candidates without exposing the auction selector or fields', () => {
    expect(TestBed.inject(CANDIDATE_AUCTIONS_ENABLED)).toBe(false);
    const fixture = TestBed.createComponent(CandidateCreateComponent);
    fixture.detectChanges();
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    expect(fixture.nativeElement.querySelector('#acquisition-type')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-auction-fields')).toBeNull();
    input(fixture, '#make', 'BMW');
    input(fixture, '#model', '320d');
    input(fixture, '#asking-price', '3000');
    submit(fixture);
    const request = http.expectOne('/api/candidates');
    expect(request.request.body.acquisitionType).toBe(0);
    expect(request.request.body.auctionDetails).toBeNull();
    expect(request.request.body.askingPrice).toBe(3000);
    request.flush(candidate);
  });

  it('keeps existing records in the list without acquisition filters or labels', () => {
    const fixture = TestBed.createComponent(CandidateListComponent);
    fixture.detectChanges();
    const request = http.expectOne((r) => r.url === '/api/candidates');
    expect(request.request.params.has('AcquisitionType')).toBe(false);
    request.flush({ items: [{ ...candidate, acquisitionType: 1 }], totalCount: 1 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('BMW');
    expect(fixture.nativeElement.querySelector('select')).toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain(en.auction.types['1']);
  });

  it('preserves historical auction data without exposing editing, bidding or a new estimate', () => {
    const fixture = TestBed.createComponent(CandidateDetailsComponent);
    fixture.detectChanges();
    const historical = {
      ...estimate,
      auctionAnalysis: {
        financialAnalysis: estimate.financialAnalysis,
        calculatedFee: 0,
        recommendedMaxBid: 2500,
        personalMaxBid: 3000,
        profitAtPersonalMaxBid: 4000,
        personalLimitExceedsRecommended: true,
        scenarioBelowTarget: false,
      },
    };
    http
      .expectOne('/api/candidates/12')
      .flush({
        ...candidate,
        acquisitionType: 1,
        askingPrice: null,
        latestEstimate: historical,
        estimateHistory: [historical],
        estimatedTotalCost: 3000,
        auctionDetails: { platform: 'BCA', lotNumber: '123', maxBid: 3000 },
      });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-candidate-auction')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-auction-estimate-summary')).toBeNull();
    expect(fixture.nativeElement.querySelector('app-estimate-form')).toBeNull();
    expect(button(fixture, en.ui.new_estimate)).toBeUndefined();
    expect(fixture.nativeElement.textContent).not.toContain(en.auction.scenarioBid);
    expect(fixture.nativeElement.textContent).toContain(en.ui.estimate_history);
    http.expectNone('/api/candidates/auction-calculation');
  });
});
