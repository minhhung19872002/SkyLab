// @ts-nocheck
import React from "react";
import { Form, Input, AutoComplete, Typography } from "antd";
import {
  getWardsByProvince,
  Province,
  Ward,
} from "../../../../utils/vietnamLocations";
import AlternatePartyBlock, { AlternatePartyField } from "./AlternatePartyBlock";

// Độ dài khớp cột DB (LabSpecimenManagementDbContext)
const REPORT_RECIPIENT_FIELDS: AlternatePartyField[] = [
  { name: "reportRecipientName", label: "Tên đơn vị nhận", placeholder: "Tên đơn vị nhận báo cáo", required: true, requiredMessage: "Vui lòng nhập tên đơn vị nhận báo cáo", maxLength: 256, full: true },
  { name: "reportRecipientAddress", label: "Địa chỉ", placeholder: "Nhập địa chỉ", required: true, requiredMessage: "Vui lòng nhập địa chỉ đơn vị nhận báo cáo", maxLength: 500, full: true },
  { name: "reportRecipientContactPerson", label: "Người liên hệ", placeholder: "Họ tên người liên hệ", maxLength: 256, full: true },
  { name: "reportRecipientPhone", label: "Số di động", placeholder: "Nhập số di động", maxLength: 50 },
  { name: "reportRecipientEmail", label: "E-mail", placeholder: "Nhập email", maxLength: 256, type: "email" },
];

const INVOICE_FIELDS: AlternatePartyField[] = [
  { name: "invoiceCompanyName", label: "Đơn vị thanh toán", placeholder: "Tên đơn vị thanh toán", required: true, requiredMessage: "Vui lòng nhập đơn vị thanh toán", maxLength: 256, full: true },
  { name: "invoiceTaxCode", label: "Mã số thuế", placeholder: "Nhập mã số thuế", required: true, requiredMessage: "Vui lòng nhập mã số thuế xuất hóa đơn", maxLength: 50, full: true },
  { name: "invoiceContactPerson", label: "Người liên hệ", placeholder: "Họ tên người liên hệ", maxLength: 256, full: true },
  { name: "invoicePhone", label: "Số di động", placeholder: "Nhập số di động", maxLength: 50 },
  { name: "invoiceEmail", label: "E-mail", placeholder: "Nhập email", maxLength: 256, type: "email" },
];

/** Nhãn có badge số thứ tự như mock */
const NumberedLabel: React.FC<{ n: number; children: React.ReactNode }> = ({ n, children }) => (
  <>
    <span className="trf-nb">{n}</span>
    {children}
  </>
);

const { Title } = Typography;

interface CustomerInfoSectionProps {
  form: any;
  isFieldLocked: (fieldName: string) => boolean;
  provinces: Province[];
  wards: Ward[];
  setWards: React.Dispatch<React.SetStateAction<Ward[]>>;
  selectedProvinceCode?: string;
  setSelectedProvinceCode: (code: string | undefined) => void;
  selectedWardCode?: string;
  setSelectedWardCode: (code: string | undefined) => void;
  organizationOptions: { value: string; label: string }[];
  organizationSearching: boolean;
  handleOrganizationSearch: (searchText: string) => void;
  handleOrganizationSelect: (value: string) => void;
  handlePhoneBlur: (e: React.FocusEvent<HTMLInputElement>) => void;
  handlePhoneEnter: () => void;
}

const CustomerInfoSection: React.FC<CustomerInfoSectionProps> = ({
  form,
  isFieldLocked,
  provinces,
  wards,
  setWards,
  selectedProvinceCode,
  setSelectedProvinceCode,
  selectedWardCode,
  setSelectedWardCode,
  organizationOptions,
  organizationSearching,
  handleOrganizationSearch,
  handleOrganizationSelect,
  handlePhoneBlur,
  handlePhoneEnter,
}) => {
  return (
    <div className="form-section trf-customer-card">
      <Title level={5} className="section-title">
        Thông tin khách hàng
      </Title>
      <div className="section-body">
        <div className="trf-customer-split">
          {/* Khách hàng */}
          <div className="trf-customer-main">
            <div className="trf-subhead trf-subhead-blue">Khách hàng</div>
            <div className="trf-grid2">
              <Form.Item
                className="s2"
                name="customerName"
                label={<NumberedLabel n={1}>Tên khách hàng</NumberedLabel>}
                normalize={(value) => value?.toUpperCase()}
                rules={[
                  { required: true, whitespace: true, message: "Vui lòng nhập tên khách hàng" },
                ]}
              >
                <AutoComplete
                  options={organizationOptions}
                  onSearch={handleOrganizationSearch}
                  onSelect={handleOrganizationSelect}
                  placeholder="Nhập tên khách hàng"
                  filterOption={false}
                  disabled={isFieldLocked("customerName")}
                  notFoundContent={
                    organizationSearching ? (
                      <span style={{ color: "#999" }}>Đang tìm kiếm...</span>
                    ) : organizationOptions.length === 0 ? null : (
                      <span style={{ color: "#999" }}>Không tìm thấy kết quả</span>
                    )
                  }
                />
              </Form.Item>
              <Form.Item
                name="province"
                label={<NumberedLabel n={2}>Tỉnh thành</NumberedLabel>}
                rules={[{ required: true, message: "Vui lòng chọn tỉnh thành" }]}
              >
                <AutoComplete
                  placeholder="Chọn"
                  allowClear
                  disabled={isFieldLocked("province")}
                  options={provinces.map((p) => ({
                    value: p.name,
                    label: p.name,
                    code: p.code,
                  }))}
                  onSelect={async (value, option) => {
                    form.setFieldsValue({
                      province: value,
                      ward: undefined,
                    });
                    setSelectedProvinceCode(option.code);
                    setSelectedWardCode(undefined);
                    const loadedWards = await getWardsByProvince(option.code);
                    setWards(loadedWards);
                  }}
                  onChange={(value) => {
                    if (!value) {
                      setSelectedProvinceCode(undefined);
                      setSelectedWardCode(undefined);
                      setWards([]);
                      form.setFieldsValue({ ward: undefined });
                    }
                  }}
                  filterOption={(input, option) =>
                    (option?.label as string)
                      ?.toLowerCase()
                      .includes(input.toLowerCase())
                  }
                />
              </Form.Item>
              <Form.Item
                name="ward"
                label={<NumberedLabel n={3}>Phường xã</NumberedLabel>}
                rules={[{ required: true, message: "Vui lòng chọn phường xã" }]}
              >
                <AutoComplete
                  placeholder="Chọn"
                  allowClear
                  disabled={isFieldLocked("ward")}
                  options={wards.map((w) => ({
                    value: w.name,
                    label: w.name,
                    code: w.code,
                  }))}
                  onSelect={(value, option) => {
                    form.setFieldsValue({ ward: value });
                    setSelectedWardCode(option.code);
                  }}
                  filterOption={(input, option) =>
                    (option?.label as string)
                      ?.toLowerCase()
                      .includes(input.toLowerCase())
                  }
                />
              </Form.Item>
              <Form.Item
                className="s2"
                name="address"
                label={<NumberedLabel n={4}>Địa chỉ</NumberedLabel>}
                rules={[{ required: true, message: "Vui lòng nhập địa chỉ" }]}
              >
                <Input
                  placeholder="Số nhà, đường, khu phố..."
                  disabled={isFieldLocked("address")}
                />
              </Form.Item>
              <Form.Item
                name="email"
                label={<NumberedLabel n={5}>Email</NumberedLabel>}
                rules={[
                  { type: "email", transform: (v: string) => v?.trim(), message: "Email không hợp lệ" },
                ]}
              >
                <Input placeholder="ten@congty.vn" maxLength={256} />
              </Form.Item>
              <Form.Item
                name="taxCode"
                label={<NumberedLabel n={6}>Mã số thuế</NumberedLabel>}
              >
                <Input
                  placeholder="Nhập mã số thuế"
                  disabled={isFieldLocked("taxCode")}
                />
              </Form.Item>
            </div>
          </div>

          {/* Liên hệ */}
          <div className="trf-customer-contact">
            <div className="trf-subhead trf-subhead-blue">Liên hệ</div>
            <div className="trf-grid2">
              <Form.Item
                className="s2"
                name="fax"
                label={<NumberedLabel n={7}>Số Fax</NumberedLabel>}
              >
                <Input placeholder="Nhập số fax" maxLength={50} />
              </Form.Item>
              <Form.Item
                className="s2"
                name="contactPerson"
                label={<NumberedLabel n={8}>Người liên hệ</NumberedLabel>}
                rules={[{ required: true, whitespace: true, message: "Vui lòng nhập người liên hệ" }]}
              >
                <AutoComplete
                  placeholder="Nhập người liên hệ"
                  allowClear
                  disabled={isFieldLocked("contactPerson")}
                  options={[]}
                />
              </Form.Item>
              <Form.Item
                className="s2"
                name="phone"
                label={<NumberedLabel n={9}>Điện thoại người liên hệ</NumberedLabel>}
                rules={[
                  { required: true, message: "Vui lòng nhập số điện thoại" },
                  {
                    pattern: /^(0|\+84)[0-9]{9,10}$/,
                    message: "Số điện thoại không hợp lệ",
                  },
                ]}
              >
                <Input
                  placeholder="Nhập số điện thoại"
                  disabled={isFieldLocked("phone")}
                  onBlur={handlePhoneBlur}
                  onPressEnter={handlePhoneEnter}
                />
              </Form.Item>
            </div>
          </div>
        </div>

        {/* 10. Đơn vị nhận báo cáo kết quả — 11. Thông tin xuất hóa đơn */}
        <div className="trf-alt-row">
          <AlternatePartyBlock
            order={10}
            title="Đơn vị nhận báo cáo kết quả"
            flagName="reportRecipientIsOther"
            fields={REPORT_RECIPIENT_FIELDS}
            disabled={isFieldLocked("reportRecipientIsOther")}
          />
          <AlternatePartyBlock
            order={11}
            title="Thông tin xuất hóa đơn"
            flagName="invoiceIsOther"
            fields={INVOICE_FIELDS}
            disabled={isFieldLocked("invoiceIsOther")}
          />
        </div>
      </div>
    </div>
  );
};

// memo: chan re-render lan tu form cha khi go phim o bang mau (handlers da useCallback)
export default React.memo(CustomerInfoSection);
