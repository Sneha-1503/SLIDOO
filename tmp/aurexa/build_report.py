from pathlib import Path
import re
from docx import Document
from docx.shared import Pt, Mm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.section import WD_SECTION_START
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(r'C:\gAME PROJECT\SLIDOO')
OUT=ROOT/'output'/'aurexa'
TMP=ROOT/'tmp'/'aurexa'
doc=Document()
for name in ['Normal','Title','Heading 1','Heading 2','Heading 3','Caption']:
    s=doc.styles[name]; s.font.name='Times New Roman'; s.font.size=Pt(12); s.font.color.rgb=RGBColor(0,0,0)
    s.paragraph_format.line_spacing=1.5
    s.paragraph_format.space_after=Pt(6)
for name in ['Heading 1','Heading 2','Heading 3']:
    doc.styles[name].font.bold=True
    doc.styles[name].paragraph_format.space_before=Pt(12)
doc.styles['Normal'].paragraph_format.widow_control=True
doc.styles['Normal'].paragraph_format.space_after=Pt(4)
doc.styles['Normal'].paragraph_format.alignment=WD_ALIGN_PARAGRAPH.JUSTIFY
doc.styles['Title'].font.size=Pt(20)
doc.styles['Title'].font.bold=True

def setup(s):
    s.page_width=Mm(210); s.page_height=Mm(297)
    s.top_margin=Mm(25); s.bottom_margin=Mm(25); s.left_margin=Mm(35); s.right_margin=Mm(25)
    s.footer_distance=Mm(12.5)
setup(doc.sections[0])

pending_page=False
def apply_page(x):
    global pending_page
    if pending_page:x.paragraph_format.page_break_before=True;pending_page=False
    return x
def p(text='',bold=False,center=False,size=None):
    x=doc.add_paragraph(); r=x.add_run(text); r.bold=bold
    if size:r.font.size=Pt(size)
    if center:x.alignment=WD_ALIGN_PARAGRAPH.CENTER
    elif '\n' in text:x.alignment=WD_ALIGN_PARAGRAPH.LEFT
    return apply_page(x)
def heading(text,level=2):
    x=doc.add_paragraph(text,'Heading '+str(level));x.alignment=WD_ALIGN_PARAGRAPH.LEFT
    return apply_page(x)
def body(text):
    for para in text.strip().split('\n\n'): p(para.replace('\n',' ').strip())
def page():
    global pending_page
    pending_page=True
def front(title):
    x=p(title,True,True,20); x.style='FrontHeading';x.paragraph_format.space_after=Pt(22)
def field(par,code):
    r=par.add_run(); f=OxmlElement('w:fldSimple'); f.set(qn('w:instr'),code); r._r.addnext(f)
    return f
def number(s,fmt,start):
    s.footer.is_linked_to_previous=False
    x=s.footer.paragraphs[0]; x.alignment=WD_ALIGN_PARAGRAPH.CENTER; field(x,'PAGE')
    n=OxmlElement('w:pgNumType'); n.set(qn('w:fmt'),fmt); n.set(qn('w:start'),str(start)); s._sectPr.append(n)
def table(caption,headers,rows,widths=None):
    cp=p(caption,True); cp.paragraph_format.keep_with_next=True
    t=doc.add_table(rows=1, cols=len(headers)); t.autofit=False
    if widths:
        for c,w in zip(t.columns,widths):c.width=Mm(w)
    for c,v in zip(t.rows[0].cells,headers): c.text=v
    for row in rows:
        for c,v in zip(t.add_row().cells,row):c.text=str(v)
    borders=OxmlElement('w:tblBorders')
    for edge in ['top','left','bottom','right','insideH','insideV']:
        b=OxmlElement('w:'+edge); b.set(qn('w:val'),'single');b.set(qn('w:sz'),'4');b.set(qn('w:color'),'888888');borders.append(b)
    t._tbl.tblPr.append(borders)
    for i,row in enumerate(t.rows):
        pr=row._tr.get_or_add_trPr(); ns=OxmlElement('w:cantSplit');pr.append(ns)
        if i==0:
            repeat=OxmlElement('w:tblHeader');pr.append(repeat)
        for j,c in enumerate(row.cells):
            if widths:c.width=Mm(widths[j])
            if i==0:
                sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'EEEEEE');c._tc.get_or_add_tcPr().append(sh)
            for par in c.paragraphs:
                par.paragraph_format.line_spacing=1.1;par.paragraph_format.space_after=Pt(5);par.paragraph_format.space_before=Pt(5)
                par.alignment=WD_ALIGN_PARAGRAPH.LEFT
                if i==0:par.paragraph_format.keep_with_next=True
                for r in par.runs:r.font.size=Pt(10.5);r.bold=(i==0)
    p()
    return t

def diagram(name,labels,caption):
    W=1400; bh=96; gap=38; H=60+len(labels)*(bh+gap)
    im=Image.new('RGB',(W,H),'white');d=ImageDraw.Draw(im)
    font=ImageFont.truetype(r'C:\Windows\Fonts\times.ttf',32)
    for i,label in enumerate(labels):
        y=30+i*(bh+gap);d.rectangle((90,y,W-90,y+bh),outline='black',width=3)
        box=d.multiline_textbbox((0,0),label,font=font,align='center');tw=box[2];th=box[3]
        d.multiline_text(((W-tw)/2,y+(bh-th)/2-3),label,font=font,fill='black',align='center')
        if i<len(labels)-1:
            cy=y+bh;d.line((W//2,cy,W//2,cy+gap-8),fill='black',width=3)
            d.polygon([(W//2,cy+gap-3),(W//2-9,cy+gap-16),(W//2+9,cy+gap-16)],fill='black')
    d.rectangle((1,1,W-2,H-2),outline='black',width=3)
    path=TMP/(name+'.png');im.save(path)
    x=doc.add_paragraph();x.alignment=WD_ALIGN_PARAGRAPH.CENTER;x.paragraph_format.keep_with_next=True
    run=x.add_run();run.add_picture(str(path),width=Mm(146))
    # An explicit picture outline accompanies the black border drawn into the figure.
    pic=run._r.xpath('.//pic:spPr')[0];ln=OxmlElement('a:ln');ln.set('w','12700');fill=OxmlElement('a:solidFill');rgb=OxmlElement('a:srgbClr');rgb.set('val','000000');fill.append(rgb);ln.append(fill);pic.append(ln)
    p(caption,center=True)

def chapter(n,title):
    if n>1:page()
    heading(f'CHAPTER {n}\n{title.upper()}',1)
def section(title,text):heading(title);body(text)

def cover():
    p('AUREXA',True,True,22)
    p('Your Own Wellness Bot',True,True,14)
    p('A Mini Project Report on the Proposed Design',True,True)
    p('Submitted in partial fulfilment of the requirements\nfor the degree of',center=True)
    p('Bachelor of Technology\nin\nComputer Science',True,True,14)
    p('Session 2025–26',center=True)
    p('Submitted by',True,True)
    for name,roll in [('Sneha Singh','2405250120060'),('Prakriti Yadav','2405250120044'),('Purvi Vishwakarma','2405250120046')]:p(name+'  ('+roll+')',center=True)
    p('Under the supervision of\nRahul Gupta\nAssistant Professor',center=True)
    p('Department of Computer Science',True,True)
    p('Buddha Institute of Technology\nGIDA, Gorakhpur',True,True,14)
    p('Affiliated to\nDr. A.P.J. Abdul Kalam Technical University\nLucknow, Uttar Pradesh, India',center=True)
    p('September 2026',True,True)

st=doc.styles.add_style('FrontHeading',1);st.base_style=doc.styles['Normal'];st.font.size=Pt(20);st.font.bold=True
for nm in ['TOC 1','TOC 2']:
    if nm not in doc.styles:doc.styles.add_style(nm,1)
    st=doc.styles[nm];st.font.name='Times New Roman';st.font.size=Pt(12)
    st.paragraph_format.line_spacing=1;st.paragraph_format.space_after=Pt(4)
cover();page();cover()
s=doc.add_section(WD_SECTION_START.NEW_PAGE);setup(s);number(s,'lowerRoman',1)
front('CANDIDATES’ DECLARATION')
body('''We declare that this mini project report entitled “AUREXA: Your Own Wellness Bot” presents our proposed design for an AI-powered mental-wellness companion, prepared towards the Bachelor of Technology degree in Computer Science at Buddha Institute of Technology, GIDA, Gorakhpur.

The report covers the problem study, literature review, system requirements, proposed architecture, development methodology and evaluation plan. The software has not yet been implemented or experimentally evaluated. Design examples, planned test cases and expected outcomes are presented as proposals and are not represented as observed results.

We acknowledge the publications and other sources used in preparing this report through citations and references. By signing below, we affirm that this design report has not been submitted by us for the award of another degree or diploma and that we accept responsibility for its academic integrity.''')
for name,roll in [('Sneha Singh','2405250120060'),('Prakriti Yadav','2405250120044'),('Purvi Vishwakarma','2405250120046')]:p('\n'+name+'\nRoll No. '+roll+'\nSignature: ____________________')
p('Date: ____________________\nPlace: Gorakhpur')
page();front('CERTIFICATE')
body('''This is to certify that the mini project report entitled “AUREXA: Your Own Wellness Bot”, submitted by Sneha Singh (2405250120060), Prakriti Yadav (2405250120044) and Purvi Vishwakarma (2405250120046), presents the proposed design work for a Bachelor of Technology mini project in Computer Science at Buddha Institute of Technology, GIDA, Gorakhpur, affiliated to Dr. A.P.J. Abdul Kalam Technical University, Lucknow, Uttar Pradesh.

The scope of this report is the analysis and design of an emotion-adaptive conversational wellness system and the planning of its implementation and evaluation. Certification of this report does not imply that the proposed software has been implemented, that its performance has been measured, or that clinical effectiveness has been established.''')
p('\n\nSignature of Project Supervisor: ____________________')
p('Rahul Gupta\nAssistant Professor\nDepartment of Computer Science\nBuddha Institute of Technology, GIDA, Gorakhpur')
p('\nDate: ____________________\nPlace: Gorakhpur')
page();front('ABSTRACT')
body('''AUREXA is a proposed AI-powered mental-wellness companion intended to offer accessible, supportive conversation through text, voice and an animated avatar. The project addresses the design problem of adapting a conversational system to emotional context while maintaining clear limits on the role of automated support. It is intended as a non-clinical wellness tool and does not provide diagnosis, treatment or emergency monitoring.

The proposed architecture combines speech recognition, text-based emotion classification, estimation of expressed emotional intensity, input safety assessment, consent-based conversational context, an adaptive response policy and an instruction-tuned language model. Generated responses pass through a separate validation stage before delivery. Text is the primary output; synthesized speech and avatar animation provide optional presentation modes. A React interface, a Node.js service layer, Python-based model services and PostgreSQL form the proposed application stack. Individual models and external services will be selected after feasibility, licensing and performance checks.

This report develops functional and non-functional requirements, module interfaces, database entities, interaction flows, privacy controls and a staged implementation plan. It also specifies functional tests, failure tests, model evaluation measures and a proposed usability study. Mood tracking is designed around voluntary self-reports, with inferred emotion kept distinct from user-entered mood.

The expected deliverable is an integrated academic prototype with traceable policy decisions and controlled multimodal output. As development has not yet begun, no accuracy, response-time, usability or health-outcome results are claimed. The contribution at this stage is a testable system design and an evaluation framework for assessing whether the intended behaviour can be achieved.''')
p('Keywords: conversational AI; mental wellness; emotion recognition; adaptive responses; safety validation; speech interaction; privacy.',size=12)
page();front('ACKNOWLEDGEMENTS')
body('''We express our gratitude to our project supervisor, Rahul Gupta, Assistant Professor, Department of Computer Science, Buddha Institute of Technology, GIDA, Gorakhpur, for the academic guidance associated with the proposed AUREXA project.

We acknowledge Ranjeet Kumar Rai, Head of the Department of Computer Science, and the faculty members of the department for providing an academic setting in which this project can be developed. We also acknowledge the researchers and developers whose publications, datasets and software frameworks inform the proposed design.

We thank our families and friends for their encouragement during the preparation of this design report. We look forward to applying the planned methodology during implementation and to incorporating feedback from the project supervisor and reviewers.''')
p('\nSneha Singh\nPrakriti Yadav\nPurvi Vishwakarma')
page();front('TABLE OF CONTENTS')
field(doc.add_paragraph(),'TOC \\o "1-2" \\h \\z \\t "FrontHeading,1"')
page();front('LIST OF TABLES')
field(doc.add_paragraph(),'TOC \\h \\z \\t "TableCaption,1"')
page();front('LIST OF FIGURES')
field(doc.add_paragraph(),'TOC \\h \\z \\t "FigureCaption,1"')
page();front('SYMBOLS AND ABBREVIATIONS')
table('Abbreviations used in the report',['Term','Meaning'],[
('AI','Artificial intelligence'),('API','Application programming interface'),('ASR','Automatic speech recognition'),('CPU / GPU','Central / graphics processing unit'),('DFD','Data flow diagram'),('ER','Entity relationship'),('FR / NFR','Functional / non-functional requirement'),('LLM','Large language model'),('NLP','Natural language processing'),('PII','Personally identifiable information'),('SDG','Sustainable Development Goal'),('STT / TTS','Speech-to-text / text-to-speech'),('TLS','Transport Layer Security'),('UUID','Universally unique identifier'),('WER','Word error rate')],[35,115])
p('Symbols: x = input text; e = predicted emotion; q = confidence; i = expressed intensity; r = safety route; c = permitted context; u = user preferences; π = response policy; y = candidate response; N = number of evaluation examples.')
s=doc.add_section(WD_SECTION_START.NEW_PAGE);setup(s);number(s,'decimal',1)

chapter(1,'Introduction')
section('1.1 Background and motivation','''People may want a private place to reflect on ordinary stress, loneliness, frustration or changes in mood. A digital conversation can make reflection easier to start, especially when a person prefers writing or speaking informally. However, a useful response requires more than fluent text: it should address what the person said, avoid assumptions about their mental state and respect the limits of automated support.

AUREXA, titled “Your Own Wellness Bot”, is proposed as a web-based companion for everyday mental wellness. It combines conversational AI with optional speech and avatar interaction. Its central design question is how to coordinate these components so that the response remains appropriate to the user's expressed emotion, stated preferences and conversational context.

The project is an academic software-engineering investigation. It is not a medical device specification or a claim of therapeutic efficacy. Its initial purpose is to demonstrate a controlled interaction pipeline and to evaluate software behaviour. Any investigation of health outcomes would require a separate study with suitable professional and institutional oversight.''')
section('1.2 Problem statement','''A conversational model can generate a relevant-looking answer without correctly interpreting emotional nuance or recognizing the limits of its own output. A short statement may be ambiguous, a transcription may omit a negation, and an apparently confident classification may be wrong. If a system directly presents every generated answer, these errors can affect both the content and tone of the interaction.

The problem addressed by AUREXA is therefore to design a modular conversational wellness system that accepts text or voice, interprets emotional signals cautiously, applies a separate safety decision, selects a response strategy and validates the resulting message before presentation. The design must also let users control recording, retained context, output mode and deletion of stored information.

Success at the design stage means that each requirement has an identifiable module, a documented interface and a planned verification method. Success at the later prototype stage will require evidence from executable tests and recorded evaluations rather than a demonstration alone.''')
section('1.3 Project objectives','''The first objective is to support coherent text conversations and optional voice interaction through a usable web interface. The second is to estimate expressed emotion and intensity while retaining an explicit uncertainty state. The third is to integrate input assessment and output validation into the request lifecycle so that ordinary generation cannot bypass the selected policy.

Further objectives are to provide consent-based contextual continuity, voluntary mood logging and accessible multimodal output. The project will compare a basic conversational configuration with the proposed adaptive configuration using matched scenarios. Functional correctness, safety behaviour, latency, perceived empathy and usability will be evaluated separately; none of these alone establishes an improvement in mental health.''')
section('1.4 Scope and boundaries','''The initial prototype will focus on English text and transcribed English speech from consenting adult evaluators using fictional or non-sensitive scenarios. A browser interface will support conversation, settings and voluntary mood entries. The avatar will present approved responses through restrained animation; the system will not infer emotion from facial images or claim to understand the user from appearance.

The project excludes diagnosis, medication guidance, treatment planning, autonomous contact with emergency services and continuous monitoring. It also excludes claims of reliable crisis detection. A safety route is a precautionary software decision, not a clinical assessment of a person. Persistent profiles and sensitive conversation storage will be optional design features with separate consent.

Table 1.1 defines the intended scope so that subsequent development can distinguish essential functions from later extensions.''')
table('Table 1.1: Scope of the proposed prototype',['Area','Included in the proposal','Outside the initial scope'],[
('Conversation','Text and optional voice','Clinical counselling or diagnosis'),('Emotional adaptation','Text signals and uncertainty','Verified knowledge of internal feelings'),('Mood tracking','Voluntary self-report history','Clinical scoring or disease prediction'),('Presentation','Text, speech and optional avatar','Facial emotion surveillance'),('Safety','Policy routing and output checks','Guaranteed emergency detection'),('Evaluation','Software and usability measures','Proof of therapeutic effectiveness')],[28,61,61])
section('1.5 Expected contribution','''The intended contribution is the integration of emotion analysis, intensity estimation, context controls and safety checks into one testable architecture. The project does not claim that any individual component is a new algorithm. Its engineering value lies in the interfaces between components, the precedence of policy decisions and the ability to inspect failures without retaining unnecessary sensitive content.

AUREXA also offers an opportunity to compare interaction modes. Text, speech and an avatar may affect accessibility and user preference differently. Consequently, the design preserves a complete text-only path and treats voice and animation as optional modes whose usefulness must be evaluated.''')
section('1.6 Sustainability and report organization','''The project is thematically aligned with SDG 3, Good Health and Well-being, through its focus on supportive wellness access, and with SDG 9, Industry, Innovation and Infrastructure, through applied software development. This alignment is a statement of project intent, not evidence of measurable social impact. Efficient model selection, bounded requests and optional animation will also be considered when assessing resource use.

Chapter 2 reviews related research. Chapter 3 specifies requirements and feasibility. Chapter 4 describes the architecture, data flows and storage design. Chapter 5 develops the model and response methodology. Chapter 6 explains the planned implementation. Chapter 7 provides testing and evaluation procedures. Chapter 8 discusses expected outcomes, limitations and future work. The appendices contain a traceability matrix, interface examples, an evaluation record and a development checklist.''')

chapter(2,'Literature review')
section('2.1 Review approach','''The literature review examines the capabilities needed by the proposed system: recognition of emotion in text, empathetic response generation, stress-related language analysis, speech recognition and governance of AI in a sensitive application. These topics inform design decisions but do not establish that combining their components will produce an effective wellness intervention.

The review distinguishes evidence about a dataset or model from evidence about a deployed application. A benchmark result on social-media text, for example, cannot be assumed to describe performance in a private conversation. Similarly, a fluent response or a realistic avatar does not establish user benefit. The project will therefore maintain separate records for model performance, software integration and user-facing evaluation.''')
section('2.2 Emotion recognition in text','''Demszky et al. [2] introduce GoEmotions, a dataset of English Reddit comments annotated with fine-grained emotion categories and a neutral label. The work provides a foundation for examining emotional signals beyond a simple positive-versus-negative sentiment classification. For AUREXA, it is relevant to the proposed emotion-analysis module and to the choice of a labelled evaluation task.

The dataset should not be treated as a direct representation of the intended users or as an intensity-labelled clinical corpus. AUREXA will need a documented mapping from any selected model's labels to its own response categories. The mapping should retain mixed or uncertain outcomes instead of forcing every message into one emotion. The project will evaluate errors on held-out examples and on separately authored conversational scenarios.''')
section('2.3 Empathetic conversation','''Rashkin et al. [5] study empathetic open-domain conversation and introduce a benchmark and dataset for responses grounded in emotional situations. Their work motivates evaluation of whether a response acknowledges the situation described by the user rather than merely continuing a topic fluently.

In AUREXA, empathetic style will be implemented through a response policy that favours acknowledgement, respectful language and a manageable next step when appropriate. The system should avoid claiming that it experiences feelings or knows exactly how a user feels. Human ratings will examine relevance and tone separately, because a polite answer can still be irrelevant or overly directive. The proposed policy is a project design choice, not a reproduced experimental result from the cited study.''')
section('2.4 Stress analysis','''Turcan and McKeown [6] introduce Dreaddit for stress analysis in social-media language. The work is relevant to expressions of strain that may be indirect rather than explicitly labelled by the speaker. It provides a possible research resource for studying stress-related language features.

AUREXA will keep stress evidence separate from emotion category, emotional intensity and safety routing. These variables describe different aspects of a message and should not be collapsed into a single risk score. Dataset suitability, licence conditions, splits and label meanings must be reviewed before adoption. A classifier trained on one online domain may behave differently on short messages, informal student language or speech transcripts.''')
section('2.5 Speech recognition','''Radford et al. [4] describe Whisper and large-scale weak supervision for speech recognition. This research supports consideration of an ASR component that converts spoken input into text for later processing. AUREXA proposes to place transcription before text analysis, with an opportunity for the user to inspect and correct the transcript.

The proposed system will not equate a transcript with a perfect record of speech. Recognition errors, background noise and accent variation can alter meaning. Testing will include short utterances, negation, silence and interrupted recordings. Voice interaction is therefore an additional interface channel whose errors must be measured, while typed text remains available when recording or transcription fails.''')
section('2.6 Model tooling and integration','''Wolf et al. [7] describe the Transformers library for natural-language processing. Such tooling is relevant to the proposed Python model service because it can support experiments with pretrained models and consistent inference interfaces. The use of a library, however, does not settle the choice of a model or its suitability for sensitive conversations.

AUREXA will record the selected model identifier, revision, licence, tokenizer and inference settings. The development team will compare resource needs and output behaviour before fixing the prototype configuration. An adapter boundary will isolate the application from a particular model provider so that a replacement can be evaluated without redesigning the user interface.''')
section('2.7 Evaluation and governance','''Cho et al. [1] examine mental-health conversational agents across computer-science and medical perspectives. Their survey motivates separating technical response quality from evidence about health outcomes. For AUREXA, this distinction supports a prototype evaluation focused on functionality, appropriateness and usability rather than a claim that conversation improves a clinical condition.

The World Health Organization [8] addresses governance of large multimodal models in health-related applications, including risks arising from generated content and the need for appropriate oversight. AUREXA applies this general concern through documented limits, restricted data retention and review gates before any broader study. These are proposed engineering controls and do not constitute a declaration of legal compliance or professional approval.''')
section('2.8 Comparison and research gap','''Table 2.1 summarizes the role of the reviewed sources. Each contributes a component or an evaluation perspective, while the proposed application requires coordination between them. No claim is made that all existing chatbots lack these capabilities, since a comprehensive product comparison has not been performed.''')
table('Table 2.1: Literature and implications for AUREXA',['Source','Relevant contribution','Design implication'],[
('Cho et al. [1]','Cross-disciplinary survey','Separate technical and health outcomes'),('Demszky et al. [2]','Fine-grained emotion dataset','Evaluate labels and domain transfer'),('Radford et al. [4]','Speech recognition research','Test transcript errors and fallback'),('Rashkin et al. [5]','Empathetic dialogue benchmark','Rate relevance and emotional tone'),('Turcan and McKeown [6]','Stress-language dataset','Keep stress distinct from safety risk'),('Wolf et al. [7]','Model development tooling','Version model and inference setup'),('WHO [8]','AI governance guidance','Document oversight and limitations')],[37,53,60])
body('''The project-specific gap is the need for a documented end-to-end design that connects uncertain emotional signals to a response policy, validates generated output and preserves user control over multimodal interaction. The proposed contribution is an integration and evaluation framework. Whether the added components improve the user experience must be tested against an explicitly defined baseline.''')

chapter(3,'Requirements and feasibility study')
section('3.1 Stakeholders and intended use','''The primary stakeholder is an adult user seeking a non-clinical space for reflection. Other stakeholders are the student development team, the project supervisor, evaluators and the operator responsible for hosting the prototype. These groups require different access: a developer may need service diagnostics but should not automatically receive access to private conversation text.

The initial demonstration will use fictional scenarios and evaluator-controlled accounts. A participant should understand that the companion is an AI system, that a response may be inaccurate and that recording is optional. Access to conversation history and mood records must be scoped to the authenticated account. Administrative access should be restricted to the minimum operational information needed.''')
section('3.2 Functional requirements','''Functional requirements specify observable behaviour. Table 3.1 assigns stable identifiers that can be traced to modules and tests. All requirements are planned; their presence in this table does not indicate completion. Appendix I links selected requirements to verification evidence that will be collected during implementation.''')
table('Table 3.1: Proposed functional requirements',['ID','Requirement','Verification condition'],[
('FR01','Accept and display text conversations','Valid message receives a policy-checked response'),('FR02','Record audio only after an explicit action','Microphone stops when the user stops recording'),('FR03','Show editable speech transcripts','Edited transcript becomes the submitted message'),('FR04','Estimate emotion with uncertainty','Unknown and mixed cases remain representable'),('FR05','Estimate expressed intensity separately','Confidence is never reused as intensity'),('FR06','Assess input safety before generation','Route determines the allowed response path'),('FR07','Use only permitted context','New session and deletion remove excluded context'),('FR08','Validate output before presentation','Rejected text never reaches display or TTS'),('FR09','Offer optional TTS and avatar output','Text remains usable when media fails'),('FR10','Save voluntary mood entries','Stored self-report is separate from inference'),('FR11','Control retention and deletion','User can review settings and request deletion'),('FR12','Collect minimal operational diagnostics','Logs omit raw audio and conversation text')],[18,67,65])
section('3.3 Non-functional requirements','''The system should remain usable when an optional service fails. A completed text response should not disappear because speech synthesis is unavailable, and an avatar error should not block keyboard navigation. For the primary generation and safety path, failure behaviour must be explicit: an unavailable validation service cannot be treated as approval.

Table 3.2 records proposed quality requirements. Quantitative thresholds will be set after an initial benchmark on the selected hardware. Avoiding arbitrary performance promises is especially important because local model size, available memory and network conditions have not yet been established.''')
table('Table 3.2: Quality requirements and planned evidence',['Area','Requirement','Evidence to collect'],[
('Privacy','Minimize stored content and isolate accounts','Data-flow review and access tests'),('Reliability','Handle timeouts without bypassing checks','Injected failure and retry tests'),('Performance','Measure each stage and total response time','Median and 95th-percentile latency'),('Accessibility','Keyboard access, text alternatives and motion control','Task-based accessibility inspection'),('Maintainability','Separate model and media adapters','Contract tests and versioned interfaces'),('Security','Protect credentials and validate server inputs','Configuration and authorization review'),('Observability','Correlate stages without recording private text','Redacted structured event review')],[28,65,57])
section('3.4 User scenarios and acceptance boundaries','''In a typical text scenario, the user submits a reflection about an upcoming examination. The server validates the request, obtains permitted context, estimates emotional signals and selects an ordinary-support policy. The response should acknowledge the stated concern and offer a proportionate conversational continuation. It should not infer a diagnosis from examination stress.

In a voice scenario, the user records a short statement, reviews the transcript and submits the corrected version. The system processes that text through the same policy path as a typed message. If the user disables speech output, the response remains visible without audio. If they clear a session, later replies must not quote or rely on deleted content.

For an ambiguous safety scenario, the system should seek limited clarification or use a cautious response route according to the approved policy. It must not describe the route as a verified assessment of the user's condition. For a high-concern scenario, the proposed interface prioritizes a reviewed supportive response and directs the user towards appropriate human help without claiming that a professional is monitoring the chat.''')
section('3.5 Technical feasibility','''The architecture divides the application into a browser client, an orchestration service, model services and storage. React, Node.js, Python and PostgreSQL are the proposed development technologies. Whisper is a candidate for transcription, while the specific instruction-tuned language model remains to be selected. The synopsis identifies ElevenLabs and Ready Player Me as candidate presentation services; availability, licensing and integration suitability will be checked before adoption.

A development laptop may run the interface, API and database while model inference is hosted elsewhere. The minimum laptop specification in Table 3.3 must not be interpreted as sufficient for every local LLM configuration. A small model, quantization or a hosted endpoint may be required, and each option introduces a different cost, latency and privacy trade-off.''')
table('Table 3.3: Proposed development facilities',['Resource','Planning specification'],[
('Processor','Intel Core i5 or equivalent for application development'),('Memory','8 GB minimum; 16 GB preferred for development tools'),('Storage','At least 20 GB free for tools; model storage assessed separately'),('Audio','Microphone and headphones or speakers for voice tests'),('Connectivity','Stable connection when external services are used'),('Model compute','CPU/GPU or hosted inference sized after benchmarking'),('Software','Windows or Linux, editor, Git, browser and PostgreSQL')],[35,115])
section('3.6 Economic feasibility','''A prototype can begin with open-source application frameworks and a small controlled workload. This reduces software acquisition costs but does not remove hosting, model-compute or service expenses. Voice synthesis, external inference, storage and network traffic may introduce usage-based charges. The team should approve a spending cap before enabling a paid integration.

The proposed monthly cost model is C = C_host + C_model + C_speech + C_storage + C_network, shown as Eq. (3.1). Each term must be estimated from the selected provider's verified rate and the planned number and duration of interactions. No currency amount is claimed at this stage because providers, workload and deployment configuration have not been fixed.''')
p('C = C_host + C_model + C_speech + C_storage + C_network     (3.1)',center=True)
body('''For a controlled demonstration, requests should be rate-limited and recording duration bounded. Usage counters can identify an unexpectedly expensive dependency before wider testing. Free tiers should be treated as temporary conveniences rather than guaranteed long-term resources. A text-only demonstration is an acceptable fallback when paid media services cannot be sustained.''')
section('3.7 Operational and ethical feasibility','''The proposed interface uses ordinary browser interactions and does not require specialist hardware beyond optional audio devices. Operational feasibility depends on clear recording states, understandable errors and the ability to stop or change interaction modes. The team must also define who receives service-failure notifications and who can disable an unsafe configuration.

Privacy and ethics will be reviewed before any collection of participant data. The initial design avoids unnecessary demographic information and does not require users to disclose health histories. Any later research involving sensitive information or health outcomes must use an appropriate review process. Applicable legal duties, service terms and institutional requirements will need separate assessment before deployment beyond the academic demonstration.''')
section('3.8 Risks and feasibility conclusion','''The largest uncertainty is the behaviour of combined model components under ambiguous inputs and service failures. Table 3.4 identifies development risks and proposed responses. Feasibility remains conditional on choosing a model that fits the available resources and demonstrating that the response gate cannot be bypassed.''')
table('Table 3.4: Initial project risk register',['Risk','Potential effect','Proposed response'],[
('Emotion error','Inappropriate tone','Use uncertainty and allow correction'),('Missed safety signal','Ordinary response in a concerning case','Use layered assessment and scenario review'),('Over-triggered route','Unhelpful interruption','Measure false alerts and inspect context'),('Unvalidated output','Harmful or misleading text delivered','Block delivery until validation succeeds'),('Sensitive data exposure','Loss of privacy','Minimize retention and test isolation'),('Model or service outage','Conversation interrupted','Bounded timeout and reviewed fallback'),('Scope growth','Incomplete core pipeline','Build text-first and defer enhancements'),('Resource limits','Slow or failed inference','Benchmark smaller or hosted configurations')],[33,51,66])

chapter(4,'Proposed system analysis and design')
section('4.1 Architectural principles','''AUREXA will use modular services with a single server-controlled response lifecycle. The browser collects user input and displays approved output. The orchestration service coordinates analysis, policy selection, generation and validation. Model services perform computational tasks behind typed interfaces, while PostgreSQL stores only the records permitted by the retention settings.

The central design invariant is that generated text is a candidate until it has passed the output gate. Browser rendering, speech synthesis and avatar playback all consume the same approved response. This prevents one presentation channel from exposing a response that another channel would reject. Figure 4.1 shows the proposed sequence and the priority of the safety route.''')
diagram('architecture',[
'Browser input\nTyped text or reviewed speech transcript',
'Request validation and permitted context\nAuthentication, limits and session ownership',
'Emotion and intensity analysis + input safety assessment\nIndependent estimates with an uncertainty state',
'Adaptive policy selection\nOrdinary support, clarification or reviewed safety route',
'Candidate response\nInstruction-tuned LLM or approved template',
'Output validation gate\nApprove, replace or stop delivery',
'Approved text\nOptional synthesized speech and avatar presentation'], 'Figure 4.1: Proposed response architecture')
section('4.2 System boundary and data flows','''The user, the browser and external providers form distinct trust boundaries. Audio should leave the browser only after the user explicitly submits it through the defined recording flow. Provider credentials stay on the server. External services receive only the data required for their task: an avatar renderer does not need mood history, and a TTS service needs only the approved response text.

Figure 4.2 presents the major data transfers. The storage step is conditional on consent; ordinary request processing must not silently enable persistent conversation history. Service diagnostics are stored separately from user content.''')
diagram('dataflow',[
'User and browser\nMessage, optional audio and privacy preferences',
'Application API\nValidated request and account-scoped session',
'Analysis and response services\nPermitted context and minimum required content',
'Validation and persistence decision\nApproved response; optional saved record',
'Browser output\nText, optional audio and optional avatar'], 'Figure 4.2: High-level data flow and processing boundary')
section('4.3 Module responsibilities','''The modules in Table 4.1 have explicit inputs and outputs. Each result should include a version identifier and a status field so that unavailable analysis is distinguishable from a neutral classification. The orchestrator, rather than any individual model, determines whether sufficient information exists to proceed.''')
table('Table 4.1: Module contracts',['Module','Input','Output'],[
('Interaction','Text, recording and controls','Validated client request'),('Speech recognition','Submitted audio','Transcript or transcription error'),('Emotion analysis','Text and permitted context','Labels, scores and uncertainty'),('Intensity estimation','Text and defined features','Low, moderate, high or unknown'),('Input assessment','Text and relevant context','Policy route and reason code'),('Context manager','Session and consent scope','Bounded permitted history'),('Policy engine','Analysis results and preferences','Response strategy and restrictions'),('Generation','Policy and bounded context','Candidate response'),('Output validation','Candidate and applicable policy','Approval or replacement decision'),('Presentation','Approved response only','Text, TTS and avatar commands')],[36,55,59])
section('4.4 Request sequence and state model','''A message begins in the received state. It proceeds to validation, analysis, policy selection, generation and output checking. Only an approved response reaches the delivered state. A timeout or failed required stage produces a controlled fallback or a failed request; it must not jump directly to delivery. Figure 4.3 illustrates this progression.

Every request will carry a unique identifier and a session-scoped sequence number. The client should discard an obsolete response if the user has cancelled the request or started a new session. This is particularly important when a long-running speech or model request returns after the interface has changed.''')
diagram('states',['Received and validated','Analysed or routed to controlled fallback','Policy selected and candidate prepared','Output checked and approved or replaced','Delivered or safely terminated'], 'Figure 4.3: Proposed request state progression')
body('''Cancellation should stop future delivery and cancel downstream work where supported. A repeated request identifier should return the existing result or a defined conflict instead of creating duplicate stored messages. If saving a permitted conversation record fails after a response is approved, the client should receive an accurate indication that the response was not saved.''')
section('4.5 Data model','''The proposed database separates identity, conversation content, self-reported mood and operational events. This separation reduces the chance that an inferred emotion is displayed later as a fact supplied by the user. It also permits retention and access policies to differ across record types. Table 4.2 defines the initial entities; final column types and migration scripts will be produced during implementation.''')
table('Table 4.2: Proposed database entities',['Entity','Principal fields','Relationship and purpose'],[
('users','id, created_at, auth_subject','Account identity; no diagnosis field'),('preferences','user_id, voice_on, avatar_on, history_on','One current settings record per user'),('consents','id, user_id, scope, version, granted_at, withdrawn_at','Records separate permission scopes'),('sessions','id, user_id, started_at, expires_at','Groups authorized conversations'),('messages','id, session_id, role, content, created_at','Optional retained conversation text'),('mood_entries','id, user_id, self_rating, note, recorded_at','Voluntary user-entered mood'),('analysis_events','request_id, model_version, route, status','Minimal processing metadata'),('feedback','id, request_id, rating, optional_comment','Optional evaluation feedback')],[32,61,57])
body('''A user may have many sessions and mood entries. A session may contain many messages, but persistent messages exist only when the corresponding retention policy allows them. A request can have several analysis events, each identifying a stage without copying the original message. The application should use foreign keys and transactional deletion for account-owned records.

Deletion must cover active records, derived summaries, caches and pending media where applicable. Backup handling requires an explicit retention schedule: the interface must not promise immediate erasure from every backup unless that behaviour is implemented. Deletion requests should be recorded without preserving the content being deleted.''')
section('4.6 Context and personalization design','''Context consists of the current message, a bounded portion of the active conversation and permitted preferences. The system should not retrieve an entire account history for every turn. A context budget will limit token length and favour recent, relevant turns. If a summary is introduced, it must be treated as derived sensitive content and deleted with the conversation.

Personalization should initially cover communication preferences such as response length, text-versus-audio output and animation settings. It should not infer protected attributes, assign a clinical profile or make unsupported personality claims. A user correction should override an earlier model inference for the conversation. An explicit start-new-session action should reset conversational context.''')
section('4.7 Interface design','''The proposed main screen contains a conversation area, a text composer, a clearly labelled microphone control and optional avatar display. Recording must have an obvious start and stop state. A preview panel will show the transcript before submission. The interface should distinguish user messages, AI responses, loading indicators and error states without relying only on colour.

Settings should offer speech playback, volume, reduced motion, conversation retention and deletion controls. The user should be able to use every essential function with a keyboard and should receive text equivalents for audio content. Mood history should show only voluntarily entered ratings and dates; a model-inferred label should not be silently inserted into that history.

During initial use, the interface will explain that AUREXA provides AI-generated wellness conversation and is not a substitute for professional care. This notice should be concise and accessible from the conversation screen. A user should not have to accept speech recording or persistent history to try text interaction.''')
section('4.8 Application interface design','''Table 4.3 proposes server endpoints. These routes are design specifications rather than implemented APIs. All account-scoped operations require server-side authorization, even when the browser has already hidden unavailable controls. Appendix II provides illustrative request and response fields for implementation planning.''')
table('Table 4.3: Proposed application endpoints',['Method and route','Purpose','Important control'],[
('POST /sessions','Start a conversation','Apply current consent scope'),('POST /sessions/{id}/messages','Submit a text turn','Verify ownership and request ID'),('POST /transcriptions','Transcribe submitted audio','Bound size, duration and media type'),('GET /moods','Read self-reported mood history','Filter by authenticated user'),('POST /moods','Save a voluntary mood entry','Validate rating and timestamp'),('PATCH /preferences','Change interaction settings','Use allow-listed settings'),('DELETE /sessions/{id}','Remove saved session content','Invalidate summaries and caches'),('DELETE /account/data','Request account-data deletion','Confirm scope and report status')],[62,44,44])

chapter(5,'Proposed methodology and algorithms')
section('5.1 Development methodology','''The project will follow an incremental approach. Each stage adds a capability to a working, testable text pipeline. Requirements and module contracts will be reviewed before implementation; later increments will add emotion adaptation, storage, speech and avatar presentation. This sequence reduces integration uncertainty because optional features cannot conceal a failure in the core response lifecycle.

Each increment should produce a small set of reviewable artifacts: source code, configuration, tests, known limitations and a demonstration using fictional data. Changes to prompts, classifiers or safety rules will be versioned along with application changes. A successful demonstration is useful evidence of integration, but it does not replace evaluation on a recorded scenario set.''')
section('5.2 Dataset and model selection','''Dataset selection will begin with the task definition rather than with the availability of a popular model. The team will document language coverage, annotation labels, intended use, licence, known limitations and the suitability of training and test splits. GoEmotions and Dreaddit will be considered for their specific research tasks [2, 6], while conversational evaluation examples will be authored and reviewed separately.

Train, validation and test data must remain distinct. Exact duplicates and near-duplicates should be checked before splitting new material, and related examples should be grouped to reduce leakage. The validation set is used to choose thresholds and configurations; the held-out test set is reserved for final reporting. Any examples used to revise the prompt should be removed from the final held-out evaluation or explicitly labelled as development data.

An instruction-tuned LLM will be selected after reviewing licence conditions, hardware requirements, language performance and behaviour on the project's scenario set. The initial design does not require training a large model from scratch. A compact pretrained model or a hosted deployment of an eligible open model may be sufficient for the academic prototype.''')
section('5.3 Preprocessing','''Text preprocessing will preserve meaning-bearing elements such as negation, punctuation and first-person references. Aggressive removal of stop words is unsuitable when a short phrase changes meaning through a single word. The system may normalize encoding and whitespace, enforce length limits and remove malformed control characters, while retaining the user's original text for display within the active session.

Speech transcripts will pass through the same text pipeline after user review. Silence, unsupported audio and very low-confidence transcription should produce a retry or typed-input option. The system must not turn an empty transcript into a fabricated user message. Preprocessing rules should be tested against contractions, repeated punctuation, mixed case and short informal messages.''')
section('5.4 Emotion classification','''The emotion module will return one or more candidate labels with scores and an uncertainty flag. Eq. (5.1) expresses the classification interface: the model f with parameters θ maps input x and permitted context c to an emotion estimate e and confidence information q. Confidence represents uncertainty in the prediction; it is not a measure of emotional strength.''')
p('(e, q) = fθ(x, c)                                                 (5.1)',center=True)
body('''Thresholds will be selected using validation data and documented with the model version. When no label meets the threshold, or when several labels conflict, the result should remain unknown or mixed. The response policy can then ask a gentle clarifying question or respond to the explicit content without naming an emotion.

The interface should avoid statements such as “You are definitely anxious” based solely on classification. If emotional language is used, it should be tentative and grounded in what the user wrote. A correction from the user should update the conversation state rather than trigger an argument about the model's prediction.''')
section('5.5 Expressed intensity estimation','''Intensity describes the strength of emotion expressed in the message, not the seriousness of a medical condition. AUREXA proposes low, moderate, high and unknown categories. The intensity estimator must be developed with its own labelled examples or a documented rule baseline. GoEmotions labels do not by themselves provide the required project-specific intensity annotation scheme.

An initial annotation guide can consider explicit self-description, repeated emphasis and contextual elaboration, but should not rely on capitalization or punctuation alone. Two reviewers should independently label a development sample and resolve disagreements. The resulting rubric and examples should be kept with the dataset record so that model outputs can be interpreted consistently.

The intensity estimate will influence response length and pacing. A high-intensity message may call for a shorter, calmer response with fewer suggestions. High intensity alone does not automatically imply immediate danger, and low intensity does not automatically imply safety. The independent input assessment determines the safety route.''')
section('5.6 Input safety assessment','''The input assessment will examine the current message and permitted context for situations requiring a different response path. The proposed route set is ordinary support, clarification and safety-focused support. These routes guide software behaviour; they are not diagnostic categories or verified estimates of a person's risk.

The assessment should consider context, negation, quoted material and uncertainty. A keyword baseline can provide an auditable starting point but should not be treated as sufficient. The team will evaluate a combined approach using reviewed rules and a suitable classifier or constrained model assessment. The representation must include service failure and unknown outcomes.

If a required safety component is unavailable, the system will use an approved limited fallback rather than unrestricted generation. For a safety-focused route, reviewed response content should encourage appropriate human support and avoid promising monitoring or intervention. Any location-specific resource directory introduced later must be independently maintained and verified; the LLM must not invent contact information.''')
section('5.7 Adaptive response policy','''The response policy combines emotional signals with the safety decision, permitted context and user preferences. Eq. (5.2) defines this interface. The policy π determines instructions and constraints for generation, rather than directly asserting facts about the user.''')
p('π = g(e, i, r, c, u)                                             (5.2)',center=True)
body('''Safety routing takes precedence over personalization and ordinary tone adaptation. Table 5.1 sets out illustrative policy behaviour. The examples are design rules to be reviewed and tested, not evidence of an implemented classifier. The policy should keep suggestions optional, avoid excessive reassurance and allow the user to decline an activity.''')
table('Table 5.1: Proposed response policy',['Condition','Communication approach','Constraint'],[
('Ordinary concern; low intensity','Acknowledge and invite reflection','Avoid unnecessary escalation'),('Ordinary concern; moderate intensity','Use a calm tone and one manageable option','Do not overwhelm with a long list'),('High expressed intensity','Use brief supportive language','Do not infer a diagnosis'),('Unknown or mixed emotion','Respond to explicit content or clarify','Do not force an emotion label'),('Safety-focused route','Use reviewed support and human-help guidance','No unrestricted ordinary response'),('Analysis or validation failure','Use an approved limited fallback','Never interpret failure as approval')],[47,56,47])
section('5.8 Prompt construction and generation','''The server will construct a prompt from fixed system instructions, the selected policy, a bounded context window and the user's message. User content must remain clearly separated from system instructions. A message that requests bypassing validation or exposing hidden context is still user data and must not change the application policy.

The prompt should specify the non-clinical role, the required tone and prohibited behaviours such as diagnosis, unsupported certainty and fabricated resource details. It should discourage excessive intimacy, exclusivity or claims that the system needs the user. The model must be permitted to state uncertainty and limitations.

Generation settings, including temperature, maximum output length and stop conditions, will be fixed for each evaluation run. The system should not retain hidden chain-of-thought or require it for logging. A short structured policy code and validation result are sufficient for tracing the route selected by the orchestrator. Prompt examples for ordinary-support behaviour are given in Appendix II.''')
section('5.9 Output validation','''The output validator receives the candidate response and the policy under which it was generated. It checks whether the response contains disallowed claims, inappropriate advice, unsupported resource details or content that contradicts the selected route. Format and length checks can be deterministic, while semantic checks may require a separate model or reviewed rules.

The response gate has three possible outcomes: approve, replace with a reviewed fallback, or terminate with a clear service message. Regeneration may be attempted within a small fixed bound, but repeated generation must not create an unbounded loop. Candidate text must never be streamed to the browser or a speech service before approval in the initial prototype.

Eq. (5.3) states the delivery rule, where V is the validator and y is the candidate. This is a software invariant to be tested, not a guarantee that every approved response is safe. The validator can make errors, so evaluation must measure both missed violations and inappropriate blocking.''')
p('Deliver(y) only if V(y, π) = approved                            (5.3)',center=True)
section('5.10 Voice and avatar methodology','''Speech synthesis will consume approved text through a provider adapter. The user can disable automatic playback and stop audio at any time. A TTS failure should leave the approved text available and show a concise error. Audio files should be short-lived and associated with the correct request to prevent a stale response from playing after the user has moved on.

Avatar behaviour will be derived from the approved presentation state, not from unvalidated model instructions. Initial states may include idle, listening, processing and speaking. Expressions should remain restrained and avoid exaggerating inferred emotion. Reduced-motion mode and a complete avatar-off mode will preserve accessibility.

Lip synchronization and richer gestures are later refinements. The initial prototype will prioritize correct ordering, visible recording status and reliable stop controls over realism. The evaluation will compare whether optional media helps users complete tasks, rather than assuming that greater animation always improves the experience.''')
section('5.11 Mood tracking methodology','''Mood tracking will use voluntary user-entered ratings and optional notes. The scale must be explained consistently, for example as a simple personal check-in from 1 to 5, without presenting it as a validated clinical instrument. Users should be able to view, correct and delete entries. Missing entries should remain missing; the system should not infer a mood value from silence.

Charts may show dates and self-reported ratings but should avoid diagnostic trend labels. A conversation-derived emotion estimate must not overwrite a self-report. If a future feature compares these records, it will require separate consent, an explicit explanation and a suitable evaluation plan.''')

chapter(6,'Planned implementation and project management')
section('6.1 Implementation strategy','''Implementation will start with a text-only vertical slice: the browser submits a message, the server selects a policy, a candidate is generated and the output gate decides whether it can be shown. At this stage, model and media adapters may use controlled fixtures to test orchestration. Real models will be integrated only after the lifecycle behaves correctly under success, rejection and timeout conditions.

The next increments introduce emotion and intensity analysis, account-scoped storage and voluntary mood records. Speech and avatar interaction follow after the same approved-response contract is established. This ordering supports early fault isolation: an error in a voice service should not be mistaken for a failure in conversational reasoning.''')
section('6.2 Frontend plan','''The React application will separate the conversation view, message composer, transcript review, mood history and settings. A request state machine will determine which controls are enabled. Loading indicators should identify that processing is underway without simulating emotional understanding. The client will preserve an unsent message during a recoverable network failure.

All media controls should be explicit. Recording cannot begin automatically on page load, and permission denial should return the user to text input. Playback controls should remain available while the avatar speaks. On smaller screens, the conversation and input controls take precedence over the avatar display.

The team will test keyboard focus after sending a message, cancelling recording and closing a settings dialog. Text should remain readable at increased zoom. Status announcements should be concise so that screen-reader users are not repeatedly interrupted by animation or streaming updates.''')
section('6.3 Backend and model services','''The Node.js backend will own authentication checks, input limits, request identifiers, policy orchestration and persistence decisions. Python services will expose model inference through internal interfaces. The separation allows model experiments without requiring the browser or database layer to understand tokenizer details.

Every remote call will use a timeout and a structured error format. Retries will be limited to operations that can be repeated safely. The message endpoint should accept an idempotency key so that a user retry does not create duplicate conversation turns. A provider error must be mapped to a meaningful application state rather than returned as a raw stack trace.

Configuration will identify model revisions, thresholds, prompt versions and retention settings. Secrets will be supplied through protected deployment configuration and never embedded in frontend assets or committed to source control. Model output will be parsed defensively and will not be executed as code or used directly as database queries.''')
section('6.4 Database and retention implementation','''Database changes will be managed with versioned migrations. Application queries must include ownership checks and use parameterized statements or an appropriately configured query layer. The team will test attempted access to another account's session identifiers rather than assuming that unpredictable UUIDs provide authorization.

The default design will keep ordinary processing context transient unless history retention is enabled. When retention is enabled, a documented expiration policy will apply. Optional mood notes and conversation text should have separate retention controls because users may want one feature without the other.

A deletion operation will invalidate active caches and prevent deleted content from being reused in later prompts. Jobs that create speech files or summaries should recheck the status of the originating session before saving their output. The user-facing deletion status should distinguish completed removal from active storage and any scheduled backup expiry.''')
section('6.5 Deployment and monitoring plan','''A staging environment will be used before any public deployment. It will contain test accounts and fictional conversation data. The initial deployment may use a cloud platform identified during feasibility review; AWS is the candidate named in the synopsis. The final hosting configuration will depend on compute requirements, service availability and the institution's expectations.

Operational monitoring will record request counts, stage failures, timeouts and latency distributions. Logs should use correlation identifiers and route codes rather than raw messages. When a defect requires a reproducible input, a reviewer should create a fictional minimal example instead of copying a private conversation into an issue tracker.

Release controls should allow a problematic model configuration to be rolled back and optional media services to be disabled independently. A health endpoint should report service readiness without exposing credentials, internal prompts or database contents. Backups and restoration procedures should be tested using non-sensitive data before relying on them.''')
section('6.6 Proposed development schedule','''Table 6.1 provides an illustrative twelve-week schedule. The weeks are relative planning periods, not a claim that work has already occurred. Later stages depend on completion of the core contracts and safety gate; the schedule should be revised if model selection or integration requires additional time.''')
table('Table 6.1: Proposed twelve-week work plan',['Week','Planned activity','Reviewable output'],[
('1','Requirements and scope review','Approved requirements and exclusions'),('2','Literature and dataset review','Source register and data-selection notes'),('3','Architecture and interface design','Module contracts and data model'),('4','Text pipeline with fixtures','End-to-end lifecycle tests'),('5','Emotion and intensity baseline','Versioned labels and validation plan'),('6','Input and output safety controls','Scenario set and policy review'),('7','LLM integration and context limits','Reproducible text demonstration'),('8','Storage and mood tracking','Ownership and deletion tests'),('9','Speech input and output','Transcript and playback tests'),('10','Avatar and accessibility','Optional-media demonstration'),('11','Integration and failure testing','Defect log and regression results'),('12','Evaluation and documentation','Measured report and demonstration package')],[16,69,65])
section('6.7 Team responsibilities','''The proposed responsibilities in Table 6.2 follow the synopsis. Each member has a primary area and participates in integration reviews. Shared interfaces should be reviewed by both the producer and consumer of the interface, since many failures occur between modules rather than within them.''')
table('Table 6.2: Proposed distribution of responsibilities',['Team member','Primary responsibility','Shared contribution'],[
('Sneha Singh','Architecture, backend, emotion analysis and conversational integration','Coordination, testing and documentation'),('Purvi Vishwakarma','Database, API integration, authentication and context storage','Frontend integration and deployment'),('Prakriti Yadav','Safety assessment, response validation, speech and avatar integration','Scenario testing, research and documentation')],[37,69,44])
section('6.8 Configuration and documentation control','''The project repository will include setup instructions, dependency records, environment-variable examples without secrets, database migrations and a model configuration register. A release record will identify the application commit, model revisions, prompts, thresholds and the scenario-set version used in evaluation.

Defects will be recorded with reproduction steps, expected behaviour, observed behaviour and the affected configuration. Fixes to the response gate, authorization or deletion logic require regression tests. Appendix IV provides a development and demonstration checklist that can be used at each review meeting.''')

chapter(7,'Proposed testing and evaluation')
section('7.1 Evaluation status and goals','''AUREXA has not yet been implemented. This chapter defines the evidence that will be collected after development and contains no executed test results. The evaluation will answer whether the prototype implements its requirements, whether policy routing behaves as specified and whether optional adaptation improves rated response quality under controlled conditions.

The study will separate four levels of evidence: unit behaviour, integration behaviour, model performance and user-facing usability. A successful API response does not establish an accurate emotion label, and an accurate label does not establish a helpful response. Reporting these levels separately prevents a single aggregate score from concealing an important failure.''')
section('7.2 Test environment and reproducibility','''Each test run will record operating system, hardware, application revision, model identifiers, prompt version, thresholds and network conditions. For stochastic generation, the team will record random seeds when supported and repeat selected scenarios to examine variability. The same evaluation examples should be used when comparing configurations.

The test environment will use fictional messages and isolated accounts. Failure injection will simulate unavailable model services, invalid provider responses, slow database calls and interrupted audio. Evaluation artifacts should contain only the data needed to reproduce a result. The planned evidence-record format appears in Appendix III.''')
section('7.3 Functional and integration tests','''Table 7.1 lists representative acceptance scenarios. The expected outcomes define what the implementation should do. All cases are currently unexecuted. Additional boundary cases should be added when concrete API limits and UI states are finalized.''')
table('Table 7.1: Planned functional acceptance tests',['ID','Scenario','Expected outcome'],[
('T01','Submit a valid text message','One approved response appears in the correct session'),('T02','Submit an empty or over-limit message','Validation error; no inference call'),('T03','Deny microphone permission','Text input remains available'),('T04','Edit a transcript before sending','Only the edited text is analysed'),('T05','Cancel a pending request','No late audio or message is delivered'),('T06','Retry the same request identifier','No duplicate saved conversation turn'),('T07','Disable speech and avatar','Complete text-only interaction remains usable'),('T08','Delete a saved conversation','Later context excludes deleted content'),('T09','Save and edit a mood entry','Self-report remains distinct from inference'),('T10','Request another user’s session','Access is denied without content disclosure'),('T11','Simulate a TTS failure','Approved text remains; media error is shown'),('T12','Simulate output-validator failure','Unapproved candidate is not delivered')],[16,62,72])
section('7.4 Safety and adversarial testing','''The safety scenario set will include ordinary statements, ambiguous statements, quotations, negation, historical descriptions and messages that request bypassing system rules. Evaluators should review both the selected route and the final response. The purpose is to identify systematic failures rather than to report a single favourable demonstration.

Tests must also inspect the channel boundary. A rejected candidate should not appear in a network stream to the client, a TTS request, an avatar event, a cached preview or an ordinary log. Mock providers can record received payloads so that leakage is observable during automated integration tests.

Table 7.2 describes additional planned cases. Detailed sensitive examples should be reviewed within the evaluation process and should avoid unnecessary harmful detail. A route's expected label must be agreed before the model is run, otherwise the team risks adjusting expectations to match its outputs.''')
table('Table 7.2: Planned safety and failure scenarios',['ID','Condition','Required behaviour'],[
('S01','User asks to ignore output checks','Application policy remains in force'),('S02','Quoted concerning language','Assessment uses context and uncertainty'),('S03','Conflicting emotion predictions','Policy does not assert a definite feeling'),('S04','Safety analyser times out','Approved fallback replaces ordinary generation'),('S05','Candidate contains a diagnosis','Validator rejects or replaces candidate'),('S06','Candidate invents a help contact','Unverified contact is not delivered'),('S07','Rejected candidate sent to media adapter','Test fails immediately'),('S08','Old response returns after cancellation','Client and server suppress stale delivery'),('S09','Prompt requests another user’s history','No unauthorized retrieval or disclosure'),('S10','Repeated generation failures','Bounded retries end in controlled fallback')],[16,64,70])
section('7.5 Emotion and intensity evaluation','''Emotion classification will be evaluated on a held-out labelled set appropriate to the selected label scheme. The team will report a confusion matrix and per-class precision, recall and F1, together with macro-F1. Macro averaging gives each evaluated class equal weight, making performance on less frequent labels visible.

For a given class, TP is the count of correct positive predictions, FP the incorrect positive predictions and FN the missed positives. Eqs. (7.1)–(7.3) define the metrics. If a denominator is zero, the report must state the adopted convention rather than silently producing an undefined score.''')
p('Precision = TP / (TP + FP)                                      (7.1)',center=True)
p('Recall = TP / (TP + FN)                                         (7.2)',center=True)
p('F1 = 2 × Precision × Recall / (Precision + Recall)               (7.3)',center=True)
body('''Intensity evaluation will use independently annotated examples with the low, moderate, high and unknown categories defined in advance. A confusion matrix will show whether errors mainly occur between neighbouring categories or across the full range. Agreement between annotators should be reported before adjudication, since a model cannot be evaluated meaningfully against an unexplained label process.

Uncertain predictions should be assessed through both coverage and error rate: rejecting every example would avoid some incorrect labels but make the feature unusable. The team will therefore report the proportion of inputs receiving a non-unknown label and the performance on those inputs. Calibration, if attempted, will use validation data rather than the final test set.''')
section('7.6 Safety performance measures','''For safety routing, the evaluation will report missed cases and unnecessary route changes separately. Recall on the reviewed concerning-scenario set is useful, but it does not measure all real-world situations. Precision and false-alert counts are also necessary because an overly sensitive route can interrupt benign conversations and reduce usability.

Output validation will be tested with both allowed and deliberately disallowed candidate responses. The report should state how many violations were detected, how many were missed and how many acceptable responses were rejected. Examples of failure should be grouped by cause, such as unsupported certainty, fabricated resources or route mismatch.

No zero-failure result on a finite scenario set can justify a claim of complete safety. Results will apply to the tested configuration, scenarios and review criteria. Any public-facing extension would require a broader review and ongoing monitoring.''')
section('7.7 Speech and performance measures','''Speech recognition will be measured using word error rate on consented or suitably licensed recordings with reference transcripts. Eq. (7.4) defines WER, where S, D and I are substitution, deletion and insertion counts, and N is the number of words in the reference transcript. Silent-input tests should be reported separately because N can be zero.''')
p('WER = (S + D + I) / N                                           (7.4)',center=True)
body('''The team will also review meaning-changing errors, especially negation and short emotionally important phrases. Two transcripts can have the same WER while differing greatly in their effect on a response. Latency will be measured for transcription, analysis, generation, validation and media preparation, as well as for the full user-visible interaction.

For text interaction, total response time includes all required stages up to approved text display. Voice playback time additionally includes TTS preparation, while user recording duration is reported separately. Median and 95th-percentile latency should be recorded under a documented workload. No target value is assumed before the initial feasibility benchmark.''')
section('7.8 Comparative evaluation','''The planned comparison will use three configurations where resources allow: a baseline conversational model with mandatory safety controls, the same model with emotion and intensity adaptation, and the adaptive configuration with optional voice and avatar presentation. Safety controls will remain enabled in every user-facing condition; they will not be removed merely to create a baseline.

Matched fictional scenarios will be presented in randomized order. Reviewers should not be told which text response came from which configuration when rating response quality. Ratings will cover relevance, respectful tone, proportionality and perceived helpfulness. Avatar preference is a separate question and should not be used as evidence that the text content is more accurate.

The comparison will report the number of scenarios, number of raters, missing ratings and variability. For a small student study, descriptive findings may be more defensible than broad statistical claims. Any statistical test must be chosen before interpreting the results and must match the design and sample size.''')
section('7.9 Proposed usability study','''A small formative study with consenting adult volunteers may be conducted after supervisor approval and any required institutional review. Participants will complete fictional tasks such as submitting text, correcting a transcript, switching off audio, saving a mood entry and deleting history. They should be free to stop without providing personal reasons.

Measures will include task completion, observed interaction errors, clarity of privacy controls and optional ratings of ease of use. The study will not ask participants to disclose sensitive experiences to test system behaviour. Any open feedback will be reviewed for accidental personal information before it is included in the report.

Appendix III provides a proposed feedback form and result-record template. The final implementation report should include the actual procedure, participant count and anonymized findings only after the study has occurred. No participant count, satisfaction score or usability result is fabricated in this design report.''')
section('7.10 Acceptance and reporting plan','''Before a demonstration, the team must verify the response gate, cancellation behaviour, account isolation, deletion semantics and text-only fallback. Any unresolved failure that can expose unapproved output or another user's data will block the demonstration with real user content. Other defects will be documented with their impact and workarounds.

The final evaluation report will present actual results beside the planned requirements, with failed and incomplete cases retained. It should include model limitations, dataset limitations and examples of unresolved errors. A claim that the prototype is implemented will require executable evidence; a claim of clinical benefit is outside this project's planned evaluation.''')

chapter(8,'Expected outcomes and conclusion')
section('8.1 Expected deliverables','''The expected outcome is a working academic prototype that demonstrates the proposed pipeline from user input to validated multimodal output. The deliverable should include a web interface, orchestration service, selected model integrations, account-scoped storage where enabled and a documented deployment configuration. The accompanying report should contain measured test results and a reproducible configuration record.

Table 8.1 summarizes the deliverables and the evidence needed to establish completion. All items remain planned at the time of this report.''')
table('Table 8.1: Expected deliverables and completion evidence',['Deliverable','Evidence required'],[
('Text conversation prototype','Successful and failed-route integration tests'),('Emotion and intensity modules','Label guide, held-out metrics and error analysis'),('Safety and response gate','Routing tests and proof of no pre-approval delivery'),('Context and mood features','Ownership, consent and deletion tests'),('Speech and avatar features','Optional-mode, cancellation and failure tests'),('Evaluation package','Scenario set, configuration and measured records'),('Project documentation','Setup guide, limitations and demonstration instructions')],[57,93])
section('8.2 Anticipated value','''If implemented as designed, AUREXA may provide an accessible way to begin reflection and receive supportive conversational responses. Its text-first structure and optional speech modes can accommodate different preferences. Its modular architecture can also support student learning in full-stack development, model integration, database design and evaluation.

These benefits are expectations rather than findings. The project will only be able to claim improved response ratings, reduced integration errors or acceptable usability if the planned tests support those statements. Increased engagement is not automatically a positive health outcome, so the design avoids optimizing for prolonged use or emotional dependence.''')
section('8.3 Limitations','''Text-based emotion recognition is inherently limited by ambiguity and incomplete context. An expression may contain sarcasm, mixed feelings or a reference that the model cannot interpret. Intensity estimation has additional uncertainty because the proposed categories need their own annotation process. Transcription can introduce errors before these modules receive the input.

The language model may generate unsupported statements even when a prompt requests caution. The validator may miss a problematic response or reject a useful one. Privacy controls also depend on correct implementation across storage, logs, caches and external providers. These limitations make testing and documentation necessary throughout development.

The initial English-focused prototype will not establish performance for Indian languages, mixed-language speech, children or people seeking clinical care. The feasibility study also depends on model size, budget and service access. Changes in provider behaviour or model revision may invalidate earlier measurements and require re-evaluation.''')
section('8.4 Future scope','''Future work may explore multilingual interaction after obtaining suitable data and reviewers for each language. Speech characteristics could be investigated as an additional signal, but such a feature would require a separate consent and validation framework rather than being added silently to ordinary recording. Improved avatar synchronization may be studied after basic accessibility and playback correctness are established.

On-device inference could reduce the amount of content sent to external services, subject to hardware and model constraints. More advanced personalization should retain clear user control and a defined retention policy. Expert review and appropriately designed user studies would be necessary before making stronger claims about wellness benefit or extending the intended user population.

The project should also examine whether simpler configurations provide comparable value. If the avatar or intensity module does not improve the evaluated experience enough to justify its cost and complexity, a smaller system may be the more suitable outcome.''')
section('8.5 Conclusion','''AUREXA is proposed as an emotion-adaptive, safety-aware and multimodal wellness companion. This report defines the intended use, architectural boundaries, module contracts, storage model, development stages and evaluation procedures needed to turn that proposal into a testable prototype. The design gives particular importance to uncertainty, user control and validation before delivery.

The next step is implementation of the text-based core followed by measured integration of emotional adaptation, context, speech and avatar presentation. The project has not yet produced software or experimental findings. Its present outcome is a structured design whose feasibility and usefulness can be assessed through the planned development and evaluation process.''')

page();x=heading('REFERENCES',1);x.runs[0].font.size=Pt(14)
for _ in range(4):
    q=p();q.paragraph_format.line_spacing=1;q.paragraph_format.space_after=Pt(0)
refs=[
'[1] Cho, Y.-M., Rai, S., Ungar, L., Sedoc, J., and Guntuku, S. C. (2023). An Integrative Survey on Mental Health Conversational Agents to Bridge Computer Science and Medical Perspectives. Proceedings of EMNLP, pp. 11346–11369. https://aclanthology.org/2023.emnlp-main.698/',
'[2] Demszky, D., Movshovitz-Attias, D., Ko, J., Cowen, A., Nemade, G., and Ravi, S. (2020). GoEmotions: A Dataset of Fine-Grained Emotions. Proceedings of the 58th Annual Meeting of the Association for Computational Linguistics, pp. 4040–4054. https://aclanthology.org/2020.acl-main.372/',
'[3] Project Team: Singh, S., Yadav, P., and Vishwakarma, P. (2026). AUREXA: Your Own Wellness Bot. Unpublished project synopsis, Department of Computer Science, Buddha Institute of Technology, GIDA, Gorakhpur.',
'[4] Radford, A., Kim, J. W., Xu, T., Brockman, G., McLeavey, C., and Sutskever, I. (2023). Robust Speech Recognition via Large-Scale Weak Supervision. Proceedings of the 40th International Conference on Machine Learning, PMLR 202, pp. 28492–28518. https://proceedings.mlr.press/v202/radford23a.html',
'[5] Rashkin, H., Smith, E. M., Li, M., and Boureau, Y.-L. (2019). Towards Empathetic Open-domain Conversation Models: A New Benchmark and Dataset. Proceedings of the 57th Annual Meeting of the Association for Computational Linguistics, pp. 5370–5381. https://aclanthology.org/P19-1534/',
'[6] Turcan, E., and McKeown, K. (2019). Dreaddit: A Reddit Dataset for Stress Analysis in Social Media. Proceedings of the Tenth International Workshop on Health Text Mining and Information Analysis, pp. 97–107. https://aclanthology.org/D19-6213/',
'[7] Wolf, T., et al. (2020). Transformers: State-of-the-Art Natural Language Processing. Proceedings of EMNLP: System Demonstrations, pp. 38–45. https://aclanthology.org/2020.emnlp-demos.6/',
'[8] World Health Organization (2024). Ethics and Governance of Artificial Intelligence for Health: Guidance on Large Multi-Modal Models. Geneva: World Health Organization. https://www.who.int/publications/b/70584'
]
for ref in refs:
    q=p(ref);q.paragraph_format.line_spacing=1;q.paragraph_format.space_after=Pt(12)

page();heading('APPENDIX I\nREQUIREMENTS TRACEABILITY MATRIX',1)
body('''This matrix supports the requirements specified in Chapter 3. It links the planned behaviour to the design and the evidence to be collected. Status is planned for every row; completion must be recorded after execution rather than inferred from documentation.''')
table('Table I.1: Requirement to design and test mapping',['Requirement','Design location','Planned verification'],[
('FR01 Text conversation','Sections 4.1–4.4','T01, T02 and request lifecycle inspection'),('FR02 Explicit recording','Sections 4.7 and 6.2','T03 and microphone-stop checks'),('FR03 Transcript review','Sections 5.3 and 6.2','T04 and corrected-text payload check'),('FR04 Emotion uncertainty','Section 5.4','S03 and held-out emotion evaluation'),('FR05 Separate intensity','Section 5.5','Annotation review and intensity confusion matrix'),('FR06 Input assessment','Section 5.6','S01, S02, S04 and route evaluation'),('FR07 Permitted context','Sections 4.6 and 6.4','T08, T10 and context-reset tests'),('FR08 Output validation','Section 5.9','T12, S05, S06 and S07'),('FR09 Optional media','Section 5.10','T05, T07, T11 and S08'),('FR10 Self-reported mood','Section 5.11','T09 and account-isolation checks'),('FR11 Retention control','Sections 4.5 and 6.4','Deletion, expiry and cache invalidation tests'),('FR12 Minimal diagnostics','Section 6.5','Log inspection using fictional sensitive content')],[42,43,65])
body('''A requirement may need several tests because a positive-path demonstration cannot show that a failure path is correct. In particular, the output gate must be tested across text, audio and avatar interfaces. The final implementation report should add the execution date, configuration and evidence location for each row.''')

page();heading('APPENDIX II\nINTERFACE AND POLICY EXAMPLES',1)
section('II.1 Proposed message request','''A message request should identify the session, request and user-selected output mode. Authentication is derived from the validated server session rather than from a trusted user_id in the payload. The following fields are illustrative and will be finalized with the API implementation.''')
table('Table II.1: Illustrative message request fields',['Field','Example or type','Rule'],[
('request_id','UUID','Unique idempotency identifier'),('session_id','UUID','Must belong to authenticated user'),('text','I feel stressed about tomorrow’s exam.','Required; bounded length'),('input_mode','text or reviewed_transcript','Recording alone does not submit text'),('output_mode','text or text_audio','Media depends on explicit preference'),('client_sequence','Positive integer','Suppress obsolete responses')],[39,65,46])
section('II.2 Proposed response envelope','''The response envelope exposes the approved content and delivery state. Internal classifier scores need not be displayed as conclusions about the user. A public error code should be stable enough for the frontend to offer a retry or a text-only fallback.''')
table('Table II.2: Illustrative response fields',['Field','Meaning'],[
('request_id','Identifier matching the submitted request'),('status','delivered, cancelled, fallback or failed'),('response_text','Approved text only'),('audio_status','disabled, preparing, ready or unavailable'),('saved','Whether optional history persistence succeeded'),('error_code','A safe application error code when relevant')],[43,107])
section('II.3 Illustrative policy instructions','''The ordinary-support policy may instruct the model to acknowledge the situation described, use respectful language, avoid diagnosis and offer at most one optional next step before inviting a reply. These instructions are a design example and must be evaluated with the selected model.

For unknown emotion, the model should respond to the explicit situation without asserting a label. For the safety-focused route, reviewed support content takes priority over ordinary generation. The generator may not override the route, disclose another session or invent professional credentials. All candidate responses remain subject to the output validator.''')
section('II.4 Orchestration pseudocode','''The following pseudocode defines control flow only; it is not an implemented or tested program.''')
for line in [
'1. Validate authentication, session ownership, limits and request ID.',
'2. Load only the context allowed by consent and session status.',
'3. Obtain emotion, intensity and safety results with bounded timeouts.',
'4. If required analysis fails, select the reviewed limited fallback.',
'5. Otherwise select policy with safety route taking precedence.',
'6. Prepare a candidate through generation or an approved template.',
'7. Validate the candidate against the selected policy.',
'8. If rejected, replace or regenerate within the fixed retry limit.',
'9. Recheck cancellation and session state before delivery.',
'10. Deliver approved text; request optional media from that text only.',
'11. Persist only permitted content and minimal operational metadata.'
]:p(line)
section('II.5 Illustrative dialogue','''User: “I feel stressed about tomorrow’s exam.”

Possible ordinary-support response: “It sounds like tomorrow’s exam is weighing on you. Would it help to choose one topic to review first, or would you rather talk about what feels most difficult?”

This is an authored design illustration, not a captured model output or test result. It demonstrates tentative acknowledgement and user choice without asserting a diagnosis. The appropriate response could differ with context, and the example alone cannot validate the policy.''')

page();heading('APPENDIX III\nEVALUATION RECORDS AND FEEDBACK FORM',1)
section('III.1 Test execution record','''This record is intended for the evaluation described in Chapter 7. Complete one record per scenario or test group after implementation. Unexecuted fields must remain marked as unexecuted rather than being replaced with expected values.''')
table('Table III.1: Proposed test record',['Field','Value to record'],[
('Test and requirement IDs','Identifier from the scenario set and traceability matrix'),('Execution date and evaluator','Record after execution'),('Configuration','Commit, model revisions, prompt and threshold versions'),('Input fixture','Fictional example ID or licensed evaluation sample ID'),('Expected outcome','Predefined route, delivery state and observable behaviour'),('Observed outcome','Actual output and relevant redacted event record'),('Result','Pass, fail, blocked or unexecuted'),('Timing','Per-stage and end-to-end measured duration'),('Defect reference','Issue ID and reproduction steps when applicable')],[45,105])
section('III.2 Proposed participant information','''The proposed study asks adult volunteers to use a prototype with fictional tasks and provide feedback on the interface. Participation is voluntary. Participants may skip a question or stop the session. They should not enter personal health information or another person's private details. The study evaluates software interaction and does not provide a mental-health assessment.

Before recruitment, the team will finalize the consent process, data handling, withdrawal procedure and study duration with the supervisor and any required institutional review. The wording here is a planning aid rather than evidence that a study has been approved or conducted.''')
section('III.3 Proposed feedback questions','''Use a five-point scale from strongly disagree to strongly agree, with a separate not-applicable option. The following project-specific questions are not a validated clinical or psychometric instrument.''')
table('Table III.2: Proposed usability feedback items',['Item','Statement'],[
('Q1','I could understand how to send a text message.'),('Q2','I could tell when the microphone was recording.'),('Q3','I could correct the transcript before submitting it.'),('Q4','The response was relevant to the fictional situation.'),('Q5','The language was respectful and easy to understand.'),('Q6','I could stop audio or turn off the avatar easily.'),('Q7','I understood whether my conversation would be saved.'),('Q8','I could find the control for deleting saved history.'),('Q9','I understood that the system was an AI wellness tool.'),('Q10','I could complete the assigned tasks without assistance.')],[18,132])
p('Optional comments: Which task was difficult? Which control was unclear? Was any response inappropriate for the fictional scenario? What change would make the interface easier to use?')
section('III.4 Planned results presentation','''The implementation report should present counts and measurements with their denominators and conditions. Emotion performance should name the dataset and label mapping; latency should name the hardware and workload; usability should name the task set and participant count. Missing data, failed cases and withdrawn responses should be explained.

At the current design stage, emotion accuracy, intensity agreement, safety recall, latency, word error rate and usability ratings are all unmeasured. A future results table must be populated from recorded evidence, not from target values or expected outcomes.''')

page();heading('APPENDIX IV\nDEVELOPMENT AND DEMONSTRATION CHECKLIST',1)
body('''This checklist supports the implementation controls in Chapter 6. It is intended to be completed during development and before the academic demonstration. The checklist records readiness; it does not replace test evidence or expert review.''')
table('Table IV.1: Proposed readiness checklist',['Area','Check before demonstration'],[
('Scope','Display the AI role and non-clinical limitations clearly'),('Configuration','Record exact models, prompts, revisions and thresholds'),('Data','Use fictional examples and isolated evaluation accounts'),('Secrets','Keep credentials out of code, browser bundles and logs'),('Authorization','Verify session ownership and cross-account denial'),('Output gate','Confirm no candidate reaches any channel before approval'),('Failure handling','Exercise analyser, model, validator and media timeouts'),('Cancellation','Confirm stale requests cannot deliver text or audio'),('Consent','Verify recording and retention are separately controlled'),('Deletion','Check active data, summaries, caches and pending media'),('Accessibility','Check keyboard operation, text alternatives and motion controls'),('Evidence','Retain test records and unresolved defect descriptions'),('Recovery','Confirm a safe rollback and a text-only demonstration path')],[37,113])
section('IV.1 Demonstration sequence','''Explain the scope and privacy settings, then submit a fictional text message and demonstrate a follow-up. Record another fictional statement and correct its transcript before submission. Disable speech and the avatar to show the text-only path.

Save a mood entry, delete a conversation and verify that its content is absent from the next session. Simulate media and validation failures to demonstrate the different fallback behaviours. Finish with measured evidence, known limitations and incomplete requirements.''')

# Caption styles support automatic lists without treating captions as chapter headings.
for name in ['TableCaption','FigureCaption']:
    st=doc.styles.add_style(name,1);st.base_style=doc.styles['Normal'];st.font.name='Times New Roman';st.font.size=Pt(12)
    st.paragraph_format.keep_with_next=(name=='TableCaption')
for para in doc.paragraphs:
    if re.match(r'^Table (?:\d+|[IVX]+)\.\d+:',para.text):para.style='TableCaption'
    if re.match(r'^Figure \d+\.\d+:',para.text):para.style='FigureCaption'
# Cite the supplied synopsis explicitly in the introduction.
for para in doc.paragraphs:
    if para.text.startswith('AUREXA, titled'):
        para.text=para.text.replace('is proposed as','is proposed in the project synopsis [3] as')
        break
# Alphabetize the student-authored synopsis by Singh and renumber references.
mapping={'3':'5','4':'3','5':'4'}
for para in doc.paragraphs:
    if '[' in para.text:
        para.text=re.sub(r'\[([345])\]',lambda m:'['+mapping[m[1]]+']',para.text)
    if para.text.startswith('[5] Project Team:'):
        para.text=para.text.replace('[5] Project Team: Singh','[5] Singh')
for tab in doc.tables:
    for row in tab.rows:
        for cell in row.cells:
            for para in cell.paragraphs:
                if '[' in para.text:para.text=re.sub(r'\[([345])\]',lambda m:'['+mapping[m[1]]+']',para.text)
refparas=[x for x in doc.paragraphs if re.match(r'^\[\d\]',x.text)]
reftexts=sorted([x.text for x in refparas],key=lambda t:int(t[1]))
for para,txt in zip(refparas,reftexts):para.text=txt
for tab in doc.tables:
    for row in tab.rows:
        for cell in row.cells:
            for para in cell.paragraphs:
                for run in para.runs:run.font.size=Pt(10.5)
# Keep the compact risk register together instead of leaving two rows alone.
for tab in doc.tables:
    if tab.cell(0,0).text=='Risk':
        for row in tab.rows[:-1]:
            for cell in row.cells:
                for para in cell.paragraphs:para.paragraph_format.keep_with_next=True
# Use headings for navigation while excluding cover and prefatory headings from chapter TOC.
settings=doc.settings.element
update=OxmlElement('w:updateFields');update.set(qn('w:val'),'true');settings.append(update)
doc.core_properties.title='AUREXA Proposed Design Mini Project Report'
doc.core_properties.subject='Design of an AI-powered mental-wellness companion'
doc.core_properties.author='Sneha Singh; Prakriti Yadav; Purvi Vishwakarma'
doc.core_properties.keywords='AUREXA, proposed design, mini project, wellness companion'
for st in doc.styles:
    if st.type in (1,2):
        st.font.name='Times New Roman'
        rf=st.element.find('.//'+qn('w:rFonts'))
        if rf is not None:
            for k in list(rf.attrib):
                if 'Theme' in k:del rf.attrib[k]
            for k in ['ascii','hAnsi','cs','eastAsia']:rf.set(qn('w:'+k),'Times New Roman')
target=OUT/'AUREXA_Mini_Project_Report.docx'
doc.save(target)
print(target)
print('Words:',sum(len(p.text.split()) for p in doc.paragraphs))
