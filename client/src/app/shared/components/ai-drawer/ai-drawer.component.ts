import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AiAnalysisResponse } from '../../../core/models/api.models';

@Component({
  selector: 'app-ai-drawer',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './ai-drawer.component.html',
  styleUrl: './ai-drawer.component.scss'
})
export class AiDrawerComponent {
  @Input() data?: AiAnalysisResponse;
}
