import { Component, AfterViewInit, Input, OnChanges, SimpleChanges } from '@angular/core';
import * as L from 'leaflet';
import { MapPointDto } from '../../../core/models/api.models';

@Component({
  selector: 'app-map-container',
  standalone: true,
  templateUrl: './map-container.component.html',
  styleUrl: './map-container.component.scss'
})
export class MapContainerComponent implements AfterViewInit, OnChanges {
  @Input() points: MapPointDto[] = [];

  private map?: L.Map;
  private markersLayer = L.layerGroup();

  ngAfterViewInit(): void {
    this.initMap();
    this.renderPoints();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['points'] && this.map) {
      this.renderPoints();
    }
  }

  private initMap(): void {
    // Centrat initial pe Cluj-Napoca
    this.map = L.map('cockpit-map').setView([46.7712, 23.6236], 8);

    L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
      attribution: '&copy; OpenStreetMap & CartoDB',
      maxZoom: 19
    }).addTo(this.map);

    this.markersLayer.addTo(this.map);
  }

  private renderPoints(): void {
    if (!this.map) return;
    this.markersLayer.clearLayers();

    if (!this.points || this.points.length === 0) return;

    const coords: L.LatLngExpression[] = [];

    this.points.forEach((pt) => {
      coords.push([pt.lat, pt.lng]);

      const color =
        pt.category === 'STATION' ? '#10b981' :
        pt.category === 'START' ? '#3b82f6' : '#ef4444';

      const marker = L.circleMarker([pt.lat, pt.lng], {
        radius: 9,
        fillColor: color,
        color: '#ffffff',
        weight: 2,
        opacity: 1,
        fillOpacity: 0.9
      }).bindPopup(`<b>${pt.label}</b><br><small>${pt.category}</small>`);

      this.markersLayer.addLayer(marker);
    });

    // Desenam o linie intre puncte pentru vizualizarea rapida a rutei
    if (coords.length > 1) {
      const polyline = L.polyline(coords, {
        color: '#1c69d4',
        weight: 4,
        dashArray: '8, 6'
      });
      this.markersLayer.addLayer(polyline);
      this.map.fitBounds(polyline.getBounds(), { padding: [40, 40] });
    }
  }
}
