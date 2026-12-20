export interface MeasureUnitTabProps {
  onDataChange?: () => void;
  refreshKey?: number;
}

export interface MeasureUnitActions {
  handleCreate: () => void;
}

export type { MeasureUnitDto, CreateUpdateMeasureUnitDto } from "../../../../services/masterDataService";
