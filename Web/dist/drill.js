export const equipment = {
  powder: { name: "ABC 분말소화기", label: "A · B · C", ink: "#ffb56f",
    procedure: "안전핀을 뽑고 호스 끝을 잡아요. 불꽃의 밑부분을 향해 레버를 누르며 좌우로 고르게 분사해요.",
    principle: "ABC 분말은 연소의 연쇄반응을 억제해요. 타는 고체 표면을 덮어 연소가 이어지기 어렵게도 해요." },
  co2: { name: "CO₂ 소화기", label: "B · C", ink: "#99ccff",
    procedure: "C 표시를 확인하고 안전핀을 뽑아요. 혼의 지정 손잡이를 잡고 장비의 불이 시작된 부분을 향해 분사해요. 차가워지는 방출부는 잡지 않아요.",
    principle: "CO₂는 불꽃 주변의 산소 농도를 낮춰요. 방출부가 차가워질 수 있으니 실제 제품의 지정 손잡이를 잡아요." },
  wet: { name: "K급 습식 소화기", label: "K", ink: "#8de3c4",
    procedure: "열원을 안전하게 끌 수 있으면 차단해요. 안전핀을 뽑고 노즐을 잡아 기름 표면에 약제를 고르게 분사해요. 물을 붓거나 냄비를 옮기지 않아요.",
    principle: "습식 약제가 뜨거운 식용유를 냉각해요. 비누화로 생긴 표면 막은 산소 접촉과 재발화를 줄여요." },
  bottle: { name: "투척용 소화용구", label: "A · 훈련용", ink: "#e9b9fb",
    procedure: "A급 표시를 확인해요. 보관함을 열고 용기를 꺼내 이 훈련의 표시된 단단한 받침을 향해 던져요. 실제 제품의 투척 위치는 제품 표시를 따르세요.",
    principle: "이 훈련의 용기는 A급 표시가 있는 수계 제품이에요. 용기가 깨지면 퍼진 약제가 타는 종이를 식혀요. 실제 제품마다 라벨과 사용법을 확인해요." }
};

export const scenarios = [
  { title: "과학실", incident: "종이가 든 휴지통", type: "A", ink: "#ffb56f", tool: "powder",
    facts: ["불이 붙은 건 휴지통 속 종이예요.", "주변에 전원이 연결된 기기나 조리유는 없어요."] },
  { title: "컴퓨터실", incident: "전원이 켜진 멀티탭", type: "C", ink: "#99ccff", tool: "co2",
    facts: ["멀티탭 표시등이 켜져 있어요.", "컴퓨터 전원 케이블이 아직 연결돼 있어요."] },
  { title: "축제 먹거리 부스", incident: "과열된 튀김 냄비", type: "K", ink: "#8de3c4", tool: "wet",
    facts: ["냄비의 식용유 표면이 타고 있어요.", "튀김을 만드는 동안 조리유가 과열됐어요."] },
  { title: "투척 훈련", incident: "종이 화재와 A급 라벨", type: "A", ink: "#e9b9fb", tool: "bottle", throwOnly: true,
    facts: ["종이에서 시작된 작은 가상 화재예요.", "연습용 투척 용기의 라벨에 A급 표시가 있어요."] }
];

export const safety = "실제 화재에서는 주변에 알리고 퇴로를 확보하세요. 불이 커지거나 연기가 많으면 곧바로 대피하고 안전한 곳에서 119에 신고하세요.";

export function grade(type, tool) {
  if (type === "A" && (tool === "powder" || tool === "bottle")) return "correct";
  if (type === "C" && (tool === "co2" || tool === "powder")) return "correct";
  if (type === "K" && tool === "wet") return "correct";
  if ((type === "C" || type === "K") && tool === "bottle") return "hazard";
  if (type === "C" && tool === "wet") return "hazard";
  return "unsuitable";
}

function mismatch(type, tool, rating) {
  if (rating === "hazard" && type === "C") return "이 수계 제품에는 C 표시가 없어요. 전기가 흐르는 설비에서는 감전 위험이 있어요.";
  if (rating === "hazard") return "뜨거운 식용유에 수계 약제를 쓰면 기름이 튀고 불이 번질 수 있어요.";
  if (type === "K") return "K 표시가 있는 제품을 고르세요. 식용유를 식히고 표면을 덮어야 재발화를 줄일 수 있어요.";
  if (tool === "co2") return "CO₂가 사라진 뒤 종이에 열이 남으면 불이 붙을 수 있어요. A 표시를 확인하세요.";
  return "훈련용 제품에 A 표시가 있는지 확인하고 다시 선택해 보세요.";
}

const duration = 90;
const supply = 16;
const green = "#8de3c4";
const pale = "#c0ccda";
const warning = "#ff8e87";

export class Drill {
  constructor(onChange = () => {}) {
    this.onChange = onChange;
    this.records = Array(4).fill(null);
    this.id = 0;
    this.begin(0);
  }

  get scenario() { return scenarios[this.id]; }
  get seconds() { return Math.ceil(Math.max(0, this.remaining)); }
  get visibleTools() { return this.scenario.throwOnly ? ["bottle"] : Object.keys(equipment); }
  get needsHeatOff() { return this.scenario.type === "K" && this.tool === "wet" && !this.heatOff; }

  begin(id) {
    if (!Number.isInteger(id) || !scenarios[id]) return;
    this.id = id;
    this.page = "observe";
    this.seen = [false, false];
    this.tool = null;
    this.pinOut = false;
    this.heatOff = false;
    this.remaining = duration;
    this.agent = supply;
    this.zones = [0, 0, 0];
    this.result = null;
    this.onChange();
  }

  reveal(index) {
    if (this.page !== "observe" || (index !== 0 && index !== 1)) return;
    this.seen[index] = true;
    this.onChange();
  }

  openTools() {
    if (this.page !== "observe" || this.seen.includes(false)) return;
    this.page = "tools";
    this.onChange();
  }

  collect(key) {
    if (this.page !== "tools" || !this.visibleTools.includes(key)) return;
    this.tool = key;
    this.pinOut = false;
    this.agent = supply;
    this.zones = [0, 0, 0];
    this.page = "operate";
    this.onChange();
  }

  changeTool() {
    if (this.page !== "operate") return;
    this.page = "tools";
    this.tool = null;
    this.zones = [0, 0, 0];
    this.onChange();
  }

  pullPin() {
    if (this.page !== "operate" || this.tool === "bottle" || this.pinOut || this.needsHeatOff) return;
    this.pinOut = true;
    this.onChange();
  }

  cutHeat() {
    if (this.page !== "operate" || !this.needsHeatOff) return;
    this.heatOff = true;
    this.onChange();
  }

  finish(kind, title, detail) {
    const correct = kind === "success";
    const key = correct ? this.tool : this.scenario.tool;
    this.page = "result";
    this.result = { kind, title, detail, key, ink: correct ? green : kind === "hazard" ? warning : pale };
    if (correct || this.records[this.id]?.kind !== "success") this.records[this.id] = this.result;
    this.onChange();
  }

  evacuate() {
    if (this.page === "result" || this.page === "records") return;
    this.finish("exit", "안전한 곳으로 대피", "불이 커지거나 연기가 많으면 직접 진화보다 대피가 우선이에요.");
  }

  tick(dt, zone = -1, firing = false) {
    if (this.page === "result" || this.page === "records") return;
    this.remaining -= dt;
    if (this.remaining <= 0) {
      this.finish("exit", "훈련 시간 종료", "진화하기 어려운 상황에서는 대피해 안전한 곳에서 신고하세요.");
      return;
    }
    if (this.page !== "operate" || !this.pinOut || !firing || this.tool === "bottle") return;
    this.agent = Math.max(0, this.agent - dt);
    if (zone >= 0 && zone <= 2) {
      const rating = grade(this.scenario.type, this.tool);
      if (rating !== "correct") {
        this.finish(rating, rating === "hazard" ? "위험한 선택" : "적응 화재를 확인하세요", mismatch(this.scenario.type, this.tool, rating));
        return;
      }
      this.zones[zone] = Math.min(1, this.zones[zone] + dt * (this.tool === "wet" ? 0.76 : 0.92));
      if (this.zones.every(area => area === 1)) this.succeed();
    }
    if (this.agent <= 0 && this.page === "operate") {
      this.finish("retry", "약제를 다 썼어요", this.tool === "wet" ?
        "노즐로 기름 표면을 조준하고 세 구역에 약제를 고르게 덮어 보세요." :
        "불꽃 아래를 조준하고 좌우로 고르게 분사해 보세요.");
    }
  }

  bottleHit(hit) {
    if (this.page !== "operate" || this.tool !== "bottle") return;
    if (!hit) {
      this.finish("retry", "목표를 벗어났어요", "불 아래의 표시된 단단한 받침을 향해 손목을 움직이며 놓아 보세요.");
      return;
    }
    const rating = grade(this.scenario.type, this.tool);
    if (rating === "correct") this.succeed();
    else this.finish(rating, "이 화재에는 위험한 용구예요", mismatch(this.scenario.type, this.tool, rating));
  }

  succeed() {
    this.finish("success", "가상 화재를 진화했어요", this.scenario.type === "C" && this.tool === "powder" ?
      "이 ABC 분말소화기에도 C 표시가 있어 전기가 흐르는 설비에 적응성이 있어요. C 표시가 있는 CO₂ 소화기도 사용할 수 있어요." :
      "화재 단서와 소화용구의 적응 표시가 맞았어요. 실제로는 재발화 여부에 유의하며 안전한 곳으로 이동하세요.");
  }

  showRecords() {
    this.page = "records";
    this.onChange();
  }
}

