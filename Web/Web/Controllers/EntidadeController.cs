using AppCore.Dtos;
using AppCore.Implementations;
using AppCore.Models;
using Infrastructure.DataTypes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    public class EntidadeController : ControllerBase
    {
        private readonly IEF_Service<Entidade> entidades;
        private readonly EF_Context context;

        public EntidadeController(IEF_Service<Entidade> _entidades, EF_Context context)
        {
            entidades = _entidades;
            this.context = context;
        }

        [HttpGet]
        [Route("Entidade/Get")]
        public async Task<string> Get([FromQuery] EntidadeParams query)
        {
            query = query != null ? query : new EntidadeParams();
            Expression<Func<Entidade, bool>> expression = e =>
                 e.ativo == query.ativo &&
                 (e.Id == query.id || query.id == 0) &&
                 (e.data >= query.data || query.data == null) &&
                 (e.texto == query.texto || query.texto == null) &&
                 (e.valor >= query.valor || query.valor == 0);

            var obj = await entidades.GetAsync(expression, query.limit, query.page);
            return JsonConvert.SerializeObject(obj);
        }

        [HttpPost]
        [Route("Entidade/Post")]
        public async Task<ActionResult<string>> Post([FromBody] Entidade entity)
        {
            if (entity.Id != 0 && context is EF_SqlServerContext && context.Database.IsSqlServer())
            {
                return BadRequest();
            }

            var obj = await entidades.AddAsync(entity);
            return JsonConvert.SerializeObject(obj);
        }

        [HttpPut]
        [Route("Entidade/Put")]
        public async Task<string> Put([FromBody] Entidade entity)
        {
            var obj = await entidades.UpdateAsync(entity);
            return JsonConvert.SerializeObject(obj);
        }

        [HttpDelete]
        [Route("Entidade/Delete")]
        public async Task<string> Delete([FromBody] Entidade entity)
        {
            var obj = await entidades.DeleteAsync(entity);
            return JsonConvert.SerializeObject(obj);
        }
    }
}
