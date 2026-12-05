import { signal } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import {
  PLACEHOLDER_PROPERTY_IMAGE,
  formatListingPrice,
} from '@App/features/explore/helpers/property-display.helper';
import type { CoreModels } from '@Core/models';

export abstract class CnBasePropertyView {
  private readonly _failedImageIds = signal<ReadonlySet<string>>(new Set());

  protected resolvePropertyImageSrc(property: CoreModels.Property): string {
    if (this._failedImageIds().has(property.id)) {
      return PLACEHOLDER_PROPERTY_IMAGE;
    }

    const firstImage = property.images[0]?.trim() ?? '';

    return firstImage.length > 0 ? firstImage : PLACEHOLDER_PROPERTY_IMAGE;
  }

  protected onImageError(propertyId: string, event: Event): void {
    if (this._failedImageIds().has(propertyId)) {
      return;
    }

    this._failedImageIds.update(current => {
      const next = new Set(current);
      next.add(propertyId);

      return next;
    });

    const target = event.target;

    if (target instanceof HTMLImageElement && !target.src.endsWith(PLACEHOLDER_PROPERTY_IMAGE)) {
      target.src = PLACEHOLDER_PROPERTY_IMAGE;
    }
  }

  protected formatPrice(property: CoreModels.Property): string {
    return formatListingPrice(property.price, property.mode);
  }

  protected formatAmount(amount: number): string {
    return formatEurAmount(amount);
  }

  protected modeLabel(mode: CoreModels.ListingMode): string {
    return mode === 'rent' ? 'De închiriat' : 'De vânzare';
  }
}
