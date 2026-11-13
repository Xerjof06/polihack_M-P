import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BaseApiService } from '../../core/services/base-api.service';
import { AiAnalysisResponse } from '../../core/models/api.models';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { MapContainerComponent } from '../../shared/components/map-container/map-container.component';
import { AiDrawerComponent } from '../../shared/components/ai-drawer/ai-drawer.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    StatCardComponent,
    MapContainerComponent,
    AiDrawerComponent
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  private api = inject(BaseApiService);

  public scenarioInput = 'Cluj-Napoca -> Sibiu (Optimizare Energie & Stații)';
  public batteryLevel = 38;
  public isLoading = signal<boolean>(false);
  public aiResponse = signal<AiAnalysisResponse | undefined>(undefined);

  ngOnInit(): void {
    this.runAiAnalysis();
  }

  public runAiAnalysis(): void {
    this.isLoading.set(true);
    this.api.analyzeScenario({
      scenarioName: this.scenarioInput,
      userInput: `Baterie curenta: ${this.batteryLevel}%`,
      telemetryContext: { batterySoc: this.batteryLevel, vehicle: 'BMW i4 eDrive40' }
    }).subscribe({
      next: (res) => {
        this.aiResponse.set(res);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }
}
