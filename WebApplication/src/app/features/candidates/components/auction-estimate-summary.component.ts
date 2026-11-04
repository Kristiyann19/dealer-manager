import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import {
  LocalizedCurrencyPipe,
  LocalizedNumberPipe,
} from '../../../shared/pipes/localized-format.pipe';
import { AuctionEstimateAnalysis, AuctionEstimateTerms } from '../models/candidate.models';
@Component({
  selector: 'app-auction-estimate-summary',
  imports: [TranslatePipe, LocalizedCurrencyPipe, LocalizedNumberPipe],
  templateUrl: './auction-estimate-summary.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuctionEstimateSummaryComponent {
  readonly analysis = input.required<AuctionEstimateAnalysis>();
  readonly terms = input<AuctionEstimateTerms | null>(null);
}
