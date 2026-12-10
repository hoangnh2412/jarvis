# Dữ liệu mẫu HRM – Doanh nghiệp Việt Nam

> Bộ dữ liệu tham khảo để khởi tạo ERP. Các mã và phân cấp dưới đây là dữ liệu mẫu, doanh nghiệp có thể điều chỉnh theo cơ cấu và chính sách nhân sự.

## 1. Job Families – Nhóm chức danh

| Code | Name | NameEn |
|---|---|---|
| JF-EXEC | Ban điều hành | Executive Management |
| JF-SALES | Kinh doanh & Phát triển thị trường | Sales & Business Development |
| JF-FIN | Tài chính & Kế toán | Finance & Accounting |
| JF-HR | Nhân sự & Hành chính | Human Resources & Administration |
| JF-IT | Công nghệ thông tin | Information Technology |
| JF-MKT | Marketing & Truyền thông | Marketing & Communications |
| JF-OPS | Sản xuất & Kỹ thuật | Operations & Engineering |
| JF-LEGAL | Pháp chế & Kiểm soát | Legal & Compliance |

## 2. Job Titles – Chức danh

| Code | ParentCode | Name | NameEn |
|---|---|---|---|
| JT-EXEC-CEO | JF-EXEC | Tổng giám đốc | Chief Executive Officer |
| JT-EXEC-DCEO | JF-EXEC | Phó Tổng giám đốc | Deputy Chief Executive Officer |
| JT-EXEC-ED | JF-EXEC | Giám đốc điều hành | Executive Director |
| JT-SALES-STAFF | JF-SALES | Nhân viên kinh doanh | Sales Executive |
| JT-SALES-BD | JF-SALES | Chuyên viên phát triển thị trường | Business Development Specialist |
| JT-SALES-CS | JF-SALES | Chuyên viên chăm sóc khách hàng | Customer Service Specialist |
| JT-SALES-RETAIL | JF-SALES | Chuyên viên bán hàng | Sales Specialist |
| JT-SALES-TENDER | JF-SALES | Chuyên viên đấu thầu | Tender Specialist |
| JT-FIN-ACCOUNTANT | JF-FIN | Kế toán viên | Accountant |
| JT-FIN-GENERAL | JF-FIN | Kế toán tổng hợp | General Accountant |
| JT-FIN-PAYABLE | JF-FIN | Kế toán thanh toán | Accounts Payable Accountant |
| JT-FIN-RECEIVABLE | JF-FIN | Kế toán công nợ | Accounts Receivable Accountant |
| JT-FIN-TAX | JF-FIN | Kế toán thuế | Tax Accountant |
| JT-FIN-CHIEF | JF-FIN | Kế toán trưởng | Chief Accountant |
| JT-FIN-ANALYST | JF-FIN | Chuyên viên tài chính | Financial Analyst |
| JT-FIN-CONTROL | JF-FIN | Chuyên viên kiểm soát nội bộ | Internal Control Specialist |
| JT-HR-RECRUIT | JF-HR | Chuyên viên tuyển dụng | Recruitment Specialist |
| JT-HR-CB | JF-HR | Chuyên viên C&B | Compensation & Benefits Specialist |
| JT-HR-TRAINING | JF-HR | Chuyên viên đào tạo | Training Specialist |
| JT-HR-ER | JF-HR | Chuyên viên quan hệ lao động | Employee Relations Specialist |
| JT-HR-ADMIN | JF-HR | Chuyên viên hành chính | Administration Specialist |
| JT-HR-RECORD | JF-HR | Chuyên viên văn thư lưu trữ | Records Management Specialist |
| JT-IT-BE | JF-IT | Lập trình viên Backend | Backend Developer |
| JT-IT-FE | JF-IT | Lập trình viên Frontend | Frontend Developer |
| JT-IT-MOBILE | JF-IT | Lập trình viên Mobile | Mobile Developer |
| JT-IT-DEVOPS | JF-IT | Kỹ sư DevOps | DevOps Engineer |
| JT-IT-DATA | JF-IT | Kỹ sư dữ liệu | Data Engineer |
| JT-IT-ARCH | JF-IT | Kiến trúc sư phần mềm | Software Architect |
| JT-IT-QA | JF-IT | Kỹ sư kiểm thử phần mềm | Software Test Engineer |
| JT-IT-BA | JF-IT | Chuyên viên phân tích nghiệp vụ | Business Analyst |
| JT-IT-SYSADMIN | JF-IT | Chuyên viên quản trị hệ thống | System Administrator |
| JT-IT-SECURITY | JF-IT | Chuyên viên an toàn thông tin | Information Security Specialist |
| JT-MKT-MARKETING | JF-MKT | Chuyên viên Marketing | Marketing Specialist |
| JT-MKT-DIGITAL | JF-MKT | Chuyên viên Digital Marketing | Digital Marketing Specialist |
| JT-MKT-SEO | JF-MKT | Chuyên viên SEO | SEO Specialist |
| JT-MKT-CONTENT | JF-MKT | Chuyên viên nội dung | Content Specialist |
| JT-MKT-DESIGN | JF-MKT | Chuyên viên thiết kế đồ họa | Graphic Designer |
| JT-MKT-COMM | JF-MKT | Chuyên viên truyền thông | Communications Specialist |
| JT-MKT-RESEARCH | JF-MKT | Chuyên viên nghiên cứu thị trường | Market Research Specialist |
| JT-OPS-PROD-ENG | JF-OPS | Kỹ sư sản xuất | Production Engineer |
| JT-OPS-MECH | JF-OPS | Kỹ sư cơ khí | Mechanical Engineer |
| JT-OPS-ELECT | JF-OPS | Kỹ sư điện | Electrical Engineer |
| JT-OPS-AUTO | JF-OPS | Kỹ sư tự động hóa | Automation Engineer |
| JT-OPS-OPERATOR | JF-OPS | Nhân viên vận hành máy | Machine Operator |
| JT-OPS-QC | JF-OPS | Nhân viên kiểm soát chất lượng | Quality Control Officer |
| JT-OPS-MAINT | JF-OPS | Chuyên viên bảo trì | Maintenance Specialist |
| JT-OPS-WAREHOUSE | JF-OPS | Nhân viên quản lý kho | Warehouse Officer |
| JT-LEGAL-LEGAL | JF-LEGAL | Chuyên viên pháp chế | Legal Specialist |
| JT-LEGAL-COMPLIANCE | JF-LEGAL | Chuyên viên tuân thủ | Compliance Specialist |
| JT-LEGAL-RISK | JF-LEGAL | Chuyên viên quản trị rủi ro | Risk Management Specialist |
| JT-LEGAL-AUDIT | JF-LEGAL | Chuyên viên kiểm toán nội bộ | Internal Auditor |
| JT-LEGAL-QUALITY | JF-LEGAL | Chuyên viên quản lý chất lượng | Quality Management Specialist |

## 3. Positions – Chức vụ

| Code | ParentCode | Name | NameEn | Level |
|---|---|---|---|---:|
| POS-CHAIR-BOARD |  | Chủ tịch Hội đồng quản trị | Chairman of the Board | 1 |
| POS-CHAIR-MEMBER |  | Chủ tịch Hội đồng thành viên | Chairman of the Members' Council | 1 |
| POS-CEO |  | Tổng giám đốc | Chief Executive Officer | 1 |
| POS-DEPUTY-CEO |  | Phó Tổng giám đốc | Deputy Chief Executive Officer | 2 |
| POS-EXEC-DIRECTOR |  | Giám đốc điều hành | Executive Director | 2 |
| POS-FUNCTION-DIRECTOR |  | Giám đốc chức năng | Functional Director | 2 |
| POS-BRANCH-DIRECTOR |  | Giám đốc chi nhánh | Branch Director | 2 |
| POS-DIVISION-HEAD |  | Trưởng khối | Division Head | 3 |
| POS-DEPUTY-DIRECTOR |  | Phó giám đốc | Deputy Director | 3 |
| POS-DEPT-HEAD |  | Trưởng phòng | Department Manager | 3 |
| POS-DEPUTY-DEPT-HEAD |  | Phó trưởng phòng | Deputy Department Manager | 3 |
| POS-BOARD-HEAD |  | Trưởng ban | Head of Committee | 3 |
| POS-DEPUTY-BOARD-HEAD |  | Phó trưởng ban | Deputy Head of Committee | 3 |
| POS-UNIT-HEAD |  | Trưởng bộ phận | Unit Manager | 4 |
| POS-DEPUTY-UNIT-HEAD |  | Phó trưởng bộ phận | Deputy Unit Manager | 4 |
| POS-TEAM-LEADER |  | Trưởng nhóm | Team Leader | 4 |
| POS-DEPUTY-TEAM-LEADER |  | Phó trưởng nhóm | Deputy Team Leader | 4 |
| POS-SUPERVISOR |  | Giám sát | Supervisor | 4 |
| POS-NONE |  | Không giữ chức vụ | No Management Position | 5 |

## 4. Grades – Ngạch

| Code | Name | NameEn | Level | Description |
|---|---|---|---:|---|
| GR-09 | Lãnh đạo cấp cao | Top Executive | 9 | Chủ tịch, Tổng giám đốc và cấp tương đương |
| GR-08 | Quản trị cấp cao | Senior Governance | 8 | Lãnh đạo cấp cao phụ trách chiến lược, quản trị |
| GR-07 | Điều hành cấp cao | Senior Executive | 7 | Phó Tổng giám đốc, lãnh đạo điều hành |
| GR-06 | Quản lý cấp cao | Senior Management | 6 | Giám đốc khối, giám đốc chức năng |
| GR-05 | Quản lý cấp trung cao | Upper Middle Management | 5 | Trưởng ban, trưởng phòng quy mô lớn |
| GR-04 | Quản lý cấp trung | Middle Management | 4 | Trưởng phòng, trưởng bộ phận |
| GR-03 | Quản lý cấp cơ sở / Chuyên gia | First-line Management / Expert | 3 | Trưởng nhóm, chuyên gia cao cấp |
| GR-02 | Chuyên viên | Specialist | 2 | Chuyên viên, kỹ sư, chuyên viên chính |
| GR-01 | Nhân viên | Staff | 1 | Nhân viên nghiệp vụ, kỹ thuật, hỗ trợ |

## 5. Grade Steps – Bậc

| Code | Name | NameEn | StepOrder |
|---|---|---|---:|
| STEP-01 | Bậc 1 | Step 1 | 1 |
| STEP-02 | Bậc 2 | Step 2 | 2 |
| STEP-03 | Bậc 3 | Step 3 | 3 |
| STEP-04 | Bậc 4 | Step 4 | 4 |

### 5.1. Quan hệ ngạch – bậc

Mỗi ngạch có 4 bậc:

| GradeCode | StepCode |
|---|---|
| GR-01 | STEP-01 |
| GR-01 | STEP-02 |
| GR-01 | STEP-03 |
| GR-01 | STEP-04 |
| GR-02 | STEP-01 |
| GR-02 | STEP-02 |
| GR-02 | STEP-03 |
| GR-02 | STEP-04 |
| GR-03 | STEP-01 |
| GR-03 | STEP-02 |
| GR-03 | STEP-03 |
| GR-03 | STEP-04 |
| GR-04 | STEP-01 |
| GR-04 | STEP-02 |
| GR-04 | STEP-03 |
| GR-04 | STEP-04 |
| GR-05 | STEP-01 |
| GR-05 | STEP-02 |
| GR-05 | STEP-03 |
| GR-05 | STEP-04 |
| GR-06 | STEP-01 |
| GR-06 | STEP-02 |
| GR-06 | STEP-03 |
| GR-06 | STEP-04 |
| GR-07 | STEP-01 |
| GR-07 | STEP-02 |
| GR-07 | STEP-03 |
| GR-07 | STEP-04 |
| GR-08 | STEP-01 |
| GR-08 | STEP-02 |
| GR-08 | STEP-03 |
| GR-08 | STEP-04 |
| GR-09 | STEP-01 |
| GR-09 | STEP-02 |
| GR-09 | STEP-03 |
| GR-09 | STEP-04 |

## 6. Ví dụ gán dữ liệu cho vị trí việc làm

| JobPositionCode | JobPositionName | JobTitleCode | PositionCode | GradeCode | StepCode |
|---|---|---|---|---|---|
| JP-IT-DEV-01 | Lập trình viên Backend | JT-IT-BE | POS-NONE | GR-02 | STEP-02 |
| JP-IT-SENIOR-01 | Lập trình viên Backend cấp cao | JT-IT-BE | POS-NONE | GR-03 | STEP-02 |
| JP-IT-LEAD-01 | Trưởng nhóm phát triển phần mềm | JT-IT-BE | POS-TEAM-LEADER | GR-03 | STEP-02 |
| JP-IT-MANAGER-01 | Trưởng phòng Công nghệ thông tin | JT-IT-ARCH | POS-DEPT-HEAD | GR-04 | STEP-03 |
| JP-FIN-ACCOUNTANT-01 | Kế toán viên | JT-FIN-ACCOUNTANT | POS-NONE | GR-01 | STEP-02 |
| JP-FIN-CHIEF-01 | Kế toán trưởng | JT-FIN-CHIEF | POS-DEPT-HEAD | GR-05 | STEP-02 |
| JP-SALES-STAFF-01 | Nhân viên kinh doanh | JT-SALES-STAFF | POS-NONE | GR-01 | STEP-01 |
| JP-SALES-MANAGER-01 | Trưởng phòng Kinh doanh | JT-SALES-STAFF | POS-DEPT-HEAD | GR-04 | STEP-03 |

## 7. Các trường dữ liệu import khuyến nghị

### 7.1. Trường chung cho danh mục

| Field | DataType | Required | Description |
|---|---|---|---|
| Code | string | Yes | Mã định danh duy nhất |
| Name | string | Yes | Tên tiếng Việt |
| NameEn | string | No | Tên tiếng Anh |
| ParentCode | string | No | Mã danh mục cha |
| Level | integer | No | Cấp độ trong cây |
| SortOrder | integer | No | Thứ tự hiển thị |
| Description | string | No | Mô tả |
| IsActive | boolean | Yes | Trạng thái sử dụng |

### 7.2. Trường riêng cho ngạch

| Field | DataType | Required | Description |
|---|---|---|---|
| GradeGroup | string | No | Nhóm ngạch |
| SalaryRangeMin | decimal | No | Mức lương tối thiểu |
| SalaryRangeMax | decimal | No | Mức lương tối đa |

### 7.3. Trường riêng cho bậc

| Field | DataType | Required | Description |
|---|---|---|---|
| GradeCode | string | Yes | Mã ngạch |
| StepCode | string | Yes | Mã bậc |
| StepOrder | integer | Yes | Thứ tự bậc |
| SalaryCoefficient | decimal | No | Hệ số lương |
| SalaryAmount | decimal | No | Mức lương tương ứng |

---

## 8. Quy ước dữ liệu

- Mã danh mục không phụ thuộc vào tên hiển thị.
- Không sử dụng chức danh để thay thế chức vụ.
- Không gắn cứng chức danh với một chức vụ duy nhất.
- Không gắn cứng chức vụ với một ngạch duy nhất.
- Một ngạch có thể có nhiều bậc.
- Mức lương và hệ số lương được cấu hình theo chính sách của từng doanh nghiệp.
- Lưu lịch sử thay đổi chức danh, chức vụ, ngạch và bậc theo thời gian hiệu lực.
