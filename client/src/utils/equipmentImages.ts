const equipmentImages: Record<string, string> = {
  'CELD-001': '/images/dell-latitude.jpg',
  'CELD-002': '/images/hp-probook.jpg',
  'CELD-003': '/images/wireless-mouse.jpg',
  'CELD-004': '/images/mechanical-keyboard.jpg',
  'CELD-005': '/images/external-monitor.png',
  'CELD-006': '/images/samsung-tablet.jpg',
}

export function getEquipmentImage(assetCode: string): string | undefined {
  return equipmentImages[assetCode]
}
