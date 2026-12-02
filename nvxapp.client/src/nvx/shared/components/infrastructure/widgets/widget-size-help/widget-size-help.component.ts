import { Component, ChangeDetectionStrategy } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/*
 Legenda delle taglie della dashboard (ANALISI_INFRASTRUCTURE_DASHBOARD.md): quanto e' largo un widget o un collegamento
 in ogni taglia (XS, S, M, L) su PC e su telefono. In fondo alle Preferenze e alla dashboard in modifica.
*/
@Component({
  selector: 'app-widget-size-help',
  templateUrl: './widget-size-help.component.html',
  styleUrls: ['./widget-size-help.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [TranslocoPipe]
})
export class WidgetSizeHelpComponent {
  public readonly taglie = ['xsmall', 'small', 'medium', 'large'];
}
