import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-stat-card',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './stat-card.component.html',
  styleUrl: './stat-card.component.scss'
})
export class StatCardComponent {
  @Input() label = 'Metric';
  @Input() value = '--';
  @Input() subtext = '';
  @Input() badge = 'LIVE';
  @Input() status: 'ok' | 'warn' = 'ok';
}
