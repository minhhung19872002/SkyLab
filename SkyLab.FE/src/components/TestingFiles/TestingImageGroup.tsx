import React from "react";
import { Button, Checkbox, Image } from "antd";
import Icon from "../common/Icon";
import AsyncSubmitButton from "../common/AsyncSubmitButton";
import fileService from "../../services/fileService";
import type { SampleTestingImageType, TestingFileImageDto } from "../../types/testing";
import UploadTrigger from "./UploadTrigger";
import { countPillColors, imageLabel } from "./utils";

export interface TestingImageSideVm {
  type: SampleTestingImageType;
  label: string;
  images: TestingFileImageDto[];
}

export interface TestingImageGroupVm {
  key: string;
  /** null = Hình ảnh chung */
  sampleId: string | null;
  chip: string;
  name: string;
  isCommon: boolean;
  canManage: boolean;
  open: boolean;
  sides: TestingImageSideVm[];
}

export interface TestingImageGroupProps {
  group: TestingImageGroupVm;
  maxPerType: number;
  picking: boolean;
  picked: Record<string, true>;
  askingImageId: string | null;
  onToggle: (groupKey: string) => void;
  onSetPicked: (imageIds: string[], on: boolean) => void;
  onUpload: (group: TestingImageGroupVm, type: SampleTestingImageType, files: File[]) => Promise<void>;
  onAskDelete: (imageId: string | null) => void;
  onDelete: (image: TestingFileImageDto) => Promise<void>;
}

/** 1 nhóm hình (Chung / 1 mẫu): header thu gọn được + 2 cột Trước / Sau thử nghiệm. */
const TestingImageGroup: React.FC<TestingImageGroupProps> = ({
  group,
  maxPerType,
  picking,
  picked,
  askingImageId,
  onToggle,
  onSetPicked,
  onUpload,
  onAskDelete,
  onDelete,
}) => {
  const [before, after] = group.sides.map((s) => s.images.length);
  const sumColor = countPillColors(before, after);
  const ofText = group.isCommon ? "hình ảnh chung" : `mẫu ${group.chip}`;

  return (
    <div className="tf-group">
      <div className={`tf-group-head${group.open ? " is-open" : ""}`} onClick={() => onToggle(group.key)}>
        <button
          type="button"
          className="tf-group-chevron"
          aria-expanded={group.open}
          aria-label={`${group.open ? "Thu gọn" : "Mở"} ${group.isCommon ? "" : "hình của "}${ofText}`}
        >
          <Icon name="chevron-right" rotate={group.open ? 90 : 0} />
        </button>
        <div className="tf-group-title">
          <span
            className="tf-group-chip"
            style={group.isCommon ? { background: "#fff", color: "#0958d9" } : { background: "#096dd9", color: "#fff" }}
          >
            {group.chip}
          </span>
          <span className="tf-group-name" title={group.name}>
            {group.name}
          </span>
        </div>
        <span className="tf-group-sum" style={{ background: sumColor.bg, color: sumColor.fg }}>
          Trước {before}/{maxPerType} · Sau {after}/{maxPerType}
        </span>
      </div>

      {group.open && (
        <div className="tf-sides">
          {group.sides.map((side) => {
            const lower = side.label.toLowerCase();
            const pickable = picking && group.canManage;
            const allPicked = side.images.length > 0 && side.images.every((img) => picked[img.id]);
            const asking = side.images.find((img) => img.id === askingImageId);
            return (
              <div key={side.type} className="tf-side">
                <div className="tf-side-body">
                  <div className="tf-side-head">
                    <span>
                      {side.label} ({side.images.length}/{maxPerType})
                    </span>
                    {!picking && group.canManage && side.images.length < maxPerType && (
                      <UploadTrigger
                        variant="side"
                        label="+ Thêm"
                        accept="image/*"
                        ariaLabel={`Thêm hình ${lower}, ${ofText}`}
                        onFiles={(files) => onUpload(group, side.type, files)}
                      />
                    )}
                    {pickable && side.images.length > 0 && (
                      <button
                        type="button"
                        className="tf-side-btn"
                        aria-label={`${allPicked ? "Bỏ chọn" : "Chọn hết"} hình ${lower}, ${ofText}`}
                        onClick={() => onSetPicked(side.images.map((img) => img.id), !allPicked)}
                      >
                        {allPicked ? "Bỏ chọn" : "Chọn hết"}
                      </button>
                    )}
                  </div>
                  <Image.PreviewGroup>
                    <div className="tf-thumbs">
                      {side.images.map((img) => {
                        const on = !!picked[img.id];
                        const cls = [
                          "tf-thumb",
                          pickable && on ? "is-picked" : "",
                          asking?.id === img.id ? "is-asking" : "",
                        ]
                          .filter(Boolean)
                          .join(" ");
                        return (
                          <div key={img.id} className={cls}>
                            <div
                              className={`tf-thumb-img${pickable ? " is-pickable" : ""}`}
                              onClick={pickable ? () => onSetPicked([img.id], !on) : undefined}
                            >
                              <Image
                                src={fileService.getFileUrl(img.fileId)}
                                alt={`${imageLabel(img)}, ${ofText}`}
                                preview={picking ? false : undefined}
                              />
                            </div>
                            <div className="tf-thumb-foot">
                              Hình {img.displayNo}
                              {!picking && group.canManage && (
                                <button
                                  type="button"
                                  className="tf-thumb-action"
                                  aria-label={`Xóa ${imageLabel(img)}, ${ofText}`}
                                  onClick={() => onAskDelete(img.id)}
                                >
                                  <Icon name="trash" />
                                </button>
                              )}
                              {pickable && (
                                <label className="tf-thumb-check">
                                  <Checkbox
                                    checked={on}
                                    aria-label={`Chọn ${imageLabel(img)}, ${ofText}`}
                                    onChange={() => onSetPicked([img.id], !on)}
                                  />
                                </label>
                              )}
                            </div>
                          </div>
                        );
                      })}
                      {side.images.length === 0 && <div className="tf-thumb-empty">Chưa có hình</div>}
                    </div>
                  </Image.PreviewGroup>
                </div>
                {asking && !picking && (
                  <div className="tf-confirm tf-confirm-stack" role="alertdialog" aria-label="Xác nhận xóa">
                    <span className="tf-confirm-text">Xóa {imageLabel(asking)}?</span>
                    <Button onClick={() => onAskDelete(null)}>Hủy</Button>
                    <AsyncSubmitButton type="default" danger label="Xóa" onSubmit={() => onDelete(asking)} />
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};

export default TestingImageGroup;
